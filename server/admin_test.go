package main

import (
	"encoding/json"
	"io"
	"net/http"
	"net/http/cookiejar"
	"os"
	"path/filepath"
	"strings"
	"testing"

	"github.com/descope/virtualwebauthn"
)

const (
	testPassword = "correct horse battery"
	testOrigin   = "http://localhost"
)

type browser struct {
	t      *testing.T
	url    string
	client *http.Client
}

func newBrowser(t *testing.T, url string) *browser {
	jar, _ := cookiejar.New(nil)
	return &browser{t, url + adminPath + "/api/", &http.Client{Jar: jar}}
}

func (b *browser) post(path, body string, want int) string {
	b.t.Helper()
	response, err := b.client.Post(b.url+path, "application/json", strings.NewReader(body))
	return b.check(response, err, want)
}

func (b *browser) check(response *http.Response, err error, want int) string {
	b.t.Helper()
	if err != nil {
		b.t.Fatal(err)
	}
	defer response.Body.Close()
	body, _ := io.ReadAll(response.Body)
	if response.StatusCode != want {
		b.t.Fatalf("got %d %s, want %d", response.StatusCode, body, want)
	}
	return string(body)
}

func (b *browser) expectAccess(want string) {
	b.t.Helper()
	response, err := b.client.Get(b.url + "state")
	if body := b.check(response, err, http.StatusOK); !strings.Contains(body, `"access":"`+want+`"`) {
		b.t.Fatalf("got %s, want %s", body, want)
	}
}

type device struct {
	party virtualwebauthn.RelyingParty
	auth  virtualwebauthn.Authenticator
	key   virtualwebauthn.Credential
}

func newDevice(store *passkeyStore) *device {
	return &device{
		virtualwebauthn.RelyingParty{Name: "Sandbreaker relay", ID: "localhost", Origin: testOrigin},
		virtualwebauthn.NewAuthenticatorWithOptions(virtualwebauthn.AuthenticatorOptions{UserHandle: store.user().UserID}),
		virtualwebauthn.NewCredential(virtualwebauthn.KeyTypeEC2),
	}
}

func (d *device) register(b *browser, want int) {
	b.t.Helper()
	options, err := virtualwebauthn.ParseAttestationOptions(b.post("register/begin", "", http.StatusOK))
	if err != nil {
		b.t.Fatal(err)
	}
	b.post("register/finish", virtualwebauthn.CreateAttestationResponse(d.party, d.auth, d.key, *options), want)
}

func (d *device) login(b *browser, want int) (answer string) {
	b.t.Helper()
	options, err := virtualwebauthn.ParseAssertionOptions(b.post("login/begin", "", http.StatusOK))
	if err != nil {
		b.t.Fatal(err)
	}
	answer = virtualwebauthn.CreateAssertionResponse(d.party, d.auth, d.key, *options)
	b.post("login/finish", answer, want)
	return answer
}

func startAdmin(t *testing.T) (r *relay, url, folder string, store *passkeyStore) {
	t.Helper()
	r, url = start(t, nil)
	folder = t.TempDir()
	store, err := openPasskeys(folder)
	if err != nil {
		t.Fatal(err)
	}
	matches, err := openMatches(folder)
	if err != nil {
		t.Fatal(err)
	}
	if err := newAdmin(r, store, matches, testOrigin, testPassword); err != nil {
		t.Fatal(err)
	}
	return r, url, folder, store
}

func TestPasswordOnlyOpensTheFirstRegistration(t *testing.T) {
	_, url, folder, store := startAdmin(t)
	first, late := newBrowser(t, url), newBrowser(t, url)
	first.expectAccess("password")
	first.post("register/begin", "", http.StatusForbidden)
	first.post("password", `{"password":"wrong"}`, http.StatusForbidden)
	first.post("password", `{"password":"`+testPassword+`"}`, http.StatusOK)
	late.post("password", `{"password":"`+testPassword+`"}`, http.StatusOK)

	// The password alone opens nothing else.
	first.expectAccess("register")
	first.post("rooms/BCDFGH/close", "", http.StatusForbidden)

	phone := newDevice(store)
	phone.register(first, http.StatusOK)
	first.expectAccess("admin")

	// Now it is worthless, also for somebody who typed it before.
	late.expectAccess("login")
	late.post("register/begin", "", http.StatusForbidden)
	late.post("password", `{"password":"`+testPassword+`"}`, http.StatusForbidden)

	first.post("logout", "", http.StatusOK)
	first.expectAccess("login")
	phone.login(first, http.StatusOK)
	first.expectAccess("admin")

	// A restart remembers the passkey.
	again, err := openPasskeys(folder)
	if err != nil || again.count() != 1 {
		t.Fatalf("%d passkeys after a restart, %v", again.count(), err)
	}
	if err := resetPasskeys(folder); err != nil {
		t.Fatal(err)
	}
	if again, err = openPasskeys(folder); err != nil || again.count() != 0 {
		t.Fatal("the reset did not forget the passkey")
	}
}

// Password managers add outputs that nobody asked for, such as credProps.
func TestPasskeysFromPasswordManagersWork(t *testing.T) {
	_, url, _, store := startAdmin(t)
	b, d := newBrowser(t, url), newDevice(store)
	b.post("password", `{"password":"`+testPassword+`"}`, http.StatusOK)
	chatty := func(answer string) string {
		var fields map[string]any
		if err := json.Unmarshal([]byte(answer), &fields); err != nil {
			t.Fatal(err)
		}
		fields["clientExtensionResults"] = map[string]any{"credProps": map[string]any{"rk": true}, "somethingNew": 1}
		changed, _ := json.Marshal(fields)
		return string(changed)
	}
	creation, err := virtualwebauthn.ParseAttestationOptions(b.post("register/begin", "", http.StatusOK))
	if err != nil {
		t.Fatal(err)
	}
	b.post("register/finish", chatty(virtualwebauthn.CreateAttestationResponse(d.party, d.auth, d.key, *creation)), http.StatusOK)
	request, err := virtualwebauthn.ParseAssertionOptions(b.post("login/begin", "", http.StatusOK))
	if err != nil {
		t.Fatal(err)
	}
	b.post("login/finish", chatty(virtualwebauthn.CreateAssertionResponse(d.party, d.auth, d.key, *request)), http.StatusOK)
}

func TestOnlyRegisteredPasskeysLogIn(t *testing.T) {
	_, url, _, store := startAdmin(t)
	b := newBrowser(t, url)
	b.post("password", `{"password":"`+testPassword+`"}`, http.StatusOK)
	phone, laptop := newDevice(store), newDevice(store)
	phone.register(b, http.StatusOK)

	stranger := newBrowser(t, url)
	laptop.login(stranger, http.StatusForbidden)
	stranger.expectAccess("login")

	// An answer cannot be used twice.
	other := newBrowser(t, url)
	answer := phone.login(other, http.StatusOK)
	stranger.post("login/begin", "", http.StatusOK)
	stranger.post("login/finish", answer, http.StatusForbidden)

	// A phone that did not check who holds it is not enough.
	phone.auth.Options.UserNotVerified = true
	phone.login(stranger, http.StatusForbidden)

	// The admin can add a spare.
	laptop.register(b, http.StatusOK)
	laptop.login(stranger, http.StatusOK)
	stranger.expectAccess("admin")
}

func TestPasswordGuessesAreLimited(t *testing.T) {
	_, url, _, _ := startAdmin(t)
	b := newBrowser(t, url)
	for range 10 {
		b.post("password", `{"password":"wrong"}`, http.StatusForbidden)
	}
	b.post("password", `{"password":"`+testPassword+`"}`, http.StatusTooManyRequests)
}

func TestOtherSitesAreRefused(t *testing.T) {
	_, url, _, _ := startAdmin(t)
	b := newBrowser(t, url)
	request, _ := http.NewRequest("POST", b.url+"password", strings.NewReader(`{"password":"`+testPassword+`"}`))
	request.Header.Set("Origin", "https://evil.example")
	request.Header.Set("Sec-Fetch-Site", "cross-site")
	response, err := b.client.Do(request)
	b.check(response, err, http.StatusForbidden)
}

func TestDamagedPasskeysDoNotBringThePasswordBack(t *testing.T) {
	folder := t.TempDir()
	for _, content := range []string{"", "{}", "{\"userId\":"} {
		if err := os.WriteFile(filepath.Join(folder, "passkeys.json"), []byte(content), 0o600); err != nil {
			t.Fatal(err)
		}
		if _, err := openPasskeys(folder); err == nil {
			t.Fatalf("%q was accepted", content)
		}
	}
}

func TestBadAdminSettingsAreRefused(t *testing.T) {
	r, _ := start(t, nil)
	store, _ := openPasskeys(t.TempDir())
	for _, setting := range [][2]string{{testOrigin, "short"}, {"http://relay.example.com", testPassword}, {"relay.example.com", testPassword}} {
		if newAdmin(r, store, nil, setting[0], setting[1]) == nil {
			t.Fatalf("%q was accepted", setting)
		}
	}
}

func TestAdminClosesARoomForGood(t *testing.T) {
	_, url, _, store := startAdmin(t)
	b := newBrowser(t, url)
	b.post("password", `{"password":"`+testPassword+`"}`, http.StatusOK)
	newDevice(store).register(b, http.StatusOK)

	h, code, secret := host(t, url, "1.1.1.1")
	guest, _ := join(t, url, code, h)
	response, err := b.client.Get(b.url + "state")
	if body := b.check(response, err, http.StatusOK); !strings.Contains(body, `"code":"`+code+`"`) || !strings.Contains(body, `"guests":1`) || !strings.Contains(body, `"ip":"2.2.2.2"`) || strings.Contains(body, secret) {
		t.Fatalf("got %s", body)
	}
	b.post("rooms/"+code+"/close", "", http.StatusOK)
	h.expectClose(closeByAdmin)
	guest.expectClose(closeByAdmin)
	dial(t, url+"/v1/host?code="+code+"&secret="+secret, "1.1.1.1").expectClose(closeByAdmin)
	dial(t, url+"/v1/join?code="+code, "2.2.2.2").expectClose(closeByAdmin)
	b.post("rooms/"+code+"/close", "", http.StatusNotFound)
	host(t, url, "1.1.1.1")
}
