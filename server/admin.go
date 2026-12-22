package main

import (
	"crypto/rand"
	"crypto/sha256"
	"crypto/subtle"
	"embed"
	"encoding/json"
	"errors"
	"log"
	"net/http"
	"net/url"
	"sync"
	"time"

	"github.com/go-webauthn/webauthn/protocol"
	"github.com/go-webauthn/webauthn/webauthn"
)

// The admin page. The password from the deployment opens it once, and only to register a passkey.
// From then on the password is worthless and the passkey is the only way in.

const (
	adminPath         = "/dou-admin"
	adminCookie       = "relay_admin"
	minPasswordLength = 12
	enrollLifetime    = 10 * time.Minute
	adminLifetime     = 12 * time.Hour
	maxSessions       = 1000
	maxAdminBody      = 64 << 10
)

//go:embed web
var webFiles embed.FS

type access int

const (
	accessNone   access = iota // has only started to log in
	accessEnroll               // has the password and may register the first passkey
	accessFull
)

type adminSession struct {
	access  access
	expires time.Time
	// The registration or login in progress. Each is used once.
	ceremony *webauthn.SessionData
}

type admin struct {
	relay    *relay
	store    *passkeyStore
	webauthn *webauthn.WebAuthn
	password [sha256.Size]byte
	secure   bool
	attempts guessGuard

	mu       sync.Mutex
	sessions map[string]*adminSession
}

// newAdmin adds the admin page to a relay. The origin is where the browser finds it, such as
// https://relay.example.com. Matches are only counted when there is a page to show them.
func newAdmin(r *relay, store *passkeyStore, matches *matchStore, origin, password string) error {
	if len(password) < minPasswordLength {
		return errors.New("the password needs at least 12 characters")
	}
	address, err := url.Parse(origin)
	if err != nil || address.Host == "" || address.Scheme != "https" && address.Hostname() != "localhost" {
		return errors.New("the origin has to look like https://relay.example.com")
	}
	origin = address.Scheme + "://" + address.Host
	keys, err := webauthn.New(&webauthn.Config{
		RPID:          address.Hostname(),
		RPDisplayName: "Sandbreaker relay",
		RPOrigins:     []string{origin},
		AuthenticatorSelection: protocol.AuthenticatorSelection{
			ResidentKey:        protocol.ResidentKeyRequirementRequired,
			RequireResidentKey: protocol.ResidentKeyRequired(),
			UserVerification:   protocol.VerificationRequired,
		},
		// Password managers send some that nobody asked for. Nothing here uses them.
		ExtensionsUnsolicitedOutputPolicy: protocol.UnsolicitedOutputPolicyIgnore,
	})
	if err != nil {
		return err
	}
	a := &admin{
		relay: r, store: store, webauthn: keys, password: sha256.Sum256([]byte(password)),
		secure:   address.Scheme == "https",
		attempts: guessGuard{limits: limits{guesses: 10, guessInterval: 10 * time.Second}, buckets: map[string]*bucket{}},
		sessions: map[string]*adminSession{},
	}

	mux := http.NewServeMux()
	mux.HandleFunc("GET "+adminPath, serveFile("index.html", "text/html; charset=utf-8"))
	mux.HandleFunc("GET "+adminPath+"/admin.js", serveFile("admin.js", "text/javascript; charset=utf-8"))
	mux.HandleFunc("GET "+adminPath+"/admin.css", serveFile("admin.css", "text/css; charset=utf-8"))
	mux.Handle("GET "+adminPath+"/{$}", http.RedirectHandler(adminPath, http.StatusSeeOther))
	mux.HandleFunc("GET "+adminPath+"/api/state", a.serveState)
	mux.HandleFunc("GET "+adminPath+"/api/statistics", a.serveStatistics)
	mux.HandleFunc("POST "+adminPath+"/api/password", a.servePassword)
	mux.HandleFunc("POST "+adminPath+"/api/register/begin", a.serveRegisterBegin)
	mux.HandleFunc("POST "+adminPath+"/api/register/finish", a.serveRegisterFinish)
	mux.HandleFunc("POST "+adminPath+"/api/login/begin", a.serveLoginBegin)
	mux.HandleFunc("POST "+adminPath+"/api/login/finish", a.serveLoginFinish)
	mux.HandleFunc("POST "+adminPath+"/api/logout", a.serveLogout)
	mux.HandleFunc("POST "+adminPath+"/api/rooms/{code}/close", a.serveCloseRoom)

	// Other sites cannot make the admin's browser send anything here.
	sameSite := http.NewCrossOriginProtection()
	if err := sameSite.AddTrustedOrigin(origin); err != nil {
		return err
	}
	handler := adminHeaders(sameSite.Handler(mux))
	r.matches = matches
	r.mux.Handle(adminPath, handler)
	r.mux.Handle(adminPath+"/", handler)
	return nil
}

func adminHeaders(next http.Handler) http.Handler {
	return http.HandlerFunc(func(w http.ResponseWriter, r *http.Request) {
		h := w.Header()
		h.Set("Content-Security-Policy", "default-src 'none'; script-src 'self'; style-src 'self'; connect-src 'self'; form-action 'none'; base-uri 'none'; frame-ancestors 'none'")
		h.Set("X-Content-Type-Options", "nosniff")
		h.Set("Referrer-Policy", "no-referrer")
		h.Set("Cache-Control", "no-store")
		r.Body = http.MaxBytesReader(w, r.Body, maxAdminBody)
		next.ServeHTTP(w, r)
	})
}

func serveFile(name, contentType string) http.HandlerFunc {
	content, err := webFiles.ReadFile("web/" + name)
	if err != nil {
		panic(err)
	}
	return func(w http.ResponseWriter, _ *http.Request) {
		w.Header().Set("Content-Type", contentType)
		_, _ = w.Write(content)
	}
}

func (a *admin) serveState(w http.ResponseWriter, r *http.Request) {
	state := struct {
		Access string       `json:"access"`
		Status *relayStatus `json:"status,omitempty"`
		Keys   int          `json:"passkeys,omitempty"`
	}{}
	switch _, session := a.session(r); {
	case session.access == accessFull:
		status := a.relay.status()
		state.Access, state.Status, state.Keys = "admin", &status, a.store.count()
	case a.store.count() > 0:
		state.Access = "login"
	case session.access == accessEnroll:
		state.Access = "register"
	default:
		state.Access = "password"
	}
	writeJSON(w, state)
}

func (a *admin) servePassword(w http.ResponseWriter, r *http.Request) {
	if a.store.count() > 0 {
		fail(w, http.StatusForbidden, "The password no longer works. Log in with the passkey.")
		return
	}
	if !a.mayTry(w, r) {
		return
	}
	var body struct{ Password string }
	if json.NewDecoder(r.Body).Decode(&body) != nil {
		fail(w, http.StatusBadRequest, "That did not work.")
		return
	}
	given := sha256.Sum256([]byte(body.Password))
	if subtle.ConstantTimeCompare(given[:], a.password[:]) != 1 {
		log.Print("admin: wrong password")
		fail(w, http.StatusForbidden, "Wrong password.")
		return
	}
	a.start(w, r, accessEnroll, enrollLifetime, nil)
	writeJSON(w, nil)
}

func (a *admin) serveRegisterBegin(w http.ResponseWriter, r *http.Request) {
	token, session := a.session(r)
	if !a.mayRegister(session) {
		fail(w, http.StatusForbidden, "Log in first.")
		return
	}
	user := a.store.user()
	options, ceremony, err := a.webauthn.BeginRegistration(user,
		webauthn.WithExclusions(webauthn.Credentials(user.WebAuthnCredentials()).CredentialDescriptors()))
	if err != nil {
		log.Printf("admin: %v", err)
		fail(w, http.StatusInternalServerError, "The passkey could not be registered.")
		return
	}
	a.setCeremony(token, ceremony)
	writeJSON(w, options.Response)
}

func (a *admin) serveRegisterFinish(w http.ResponseWriter, r *http.Request) {
	token, session := a.session(r)
	ceremony := a.takeCeremony(token)
	if !a.mayRegister(session) || ceremony == nil {
		fail(w, http.StatusForbidden, "Log in first.")
		return
	}
	credential, err := a.webauthn.FinishRegistration(a.store.user(), *ceremony, r)
	if err != nil {
		log.Printf("admin: registration failed: %s", explain(err))
		// Whoever gets here has logged in, and may know why.
		fail(w, http.StatusBadRequest, "The server did not accept the passkey: "+explain(err))
		return
	}
	// The store checks once more that a first passkey really is the first.
	if err := a.store.add(*credential, session.access == accessEnroll); err != nil {
		log.Printf("admin: %v", err)
		fail(w, http.StatusInternalServerError, "The passkey could not be saved. See the log of the server.")
		return
	}
	log.Print("admin: passkey registered")
	if session.access == accessEnroll {
		a.endAll()
		a.start(w, r, accessFull, adminLifetime, nil)
	}
	writeJSON(w, nil)
}

func (a *admin) serveLoginBegin(w http.ResponseWriter, r *http.Request) {
	if !a.mayTry(w, r) {
		return
	}
	options, ceremony, err := a.webauthn.BeginDiscoverableLogin(webauthn.WithUserVerification(protocol.VerificationRequired))
	if err != nil {
		log.Printf("admin: %v", err)
		fail(w, http.StatusInternalServerError, "That did not work.")
		return
	}
	if !a.start(w, r, accessNone, enrollLifetime, ceremony) {
		fail(w, http.StatusServiceUnavailable, "Too many logins at once. Try again later.")
		return
	}
	writeJSON(w, options.Response)
}

func (a *admin) serveLoginFinish(w http.ResponseWriter, r *http.Request) {
	token, _ := a.session(r)
	ceremony := a.takeCeremony(token)
	if ceremony == nil {
		fail(w, http.StatusForbidden, "The login took too long. Try again.")
		return
	}
	user := a.store.user()
	credential, err := a.webauthn.FinishDiscoverableLogin(func(_, handle []byte) (webauthn.User, error) {
		if subtle.ConstantTimeCompare(handle, user.WebAuthnID()) != 1 {
			return nil, errors.New("unknown user")
		}
		return user, nil
	}, *ceremony, r)
	if err != nil || credential.Authenticator.CloneWarning {
		log.Printf("admin: login refused: %s", explain(err))
		fail(w, http.StatusForbidden, "The passkey was not accepted.")
		return
	}
	if err := a.store.update(*credential); err != nil {
		log.Printf("admin: %v", err)
	}
	log.Print("admin: logged in")
	a.start(w, r, accessFull, adminLifetime, nil)
	writeJSON(w, nil)
}

func (a *admin) serveLogout(w http.ResponseWriter, r *http.Request) {
	token, _ := a.session(r)
	a.mu.Lock()
	delete(a.sessions, token)
	a.mu.Unlock()
	a.setCookie(w, "", -1)
	writeJSON(w, nil)
}

func (a *admin) serveCloseRoom(w http.ResponseWriter, r *http.Request) {
	if _, session := a.session(r); session.access != accessFull {
		fail(w, http.StatusForbidden, "Log in first.")
		return
	}
	if !a.relay.closeForGood(normalize(r.PathValue("code"))) {
		fail(w, http.StatusNotFound, "The room has already closed.")
		return
	}
	log.Print("admin: closed a room")
	writeJSON(w, nil)
}

func (a *admin) mayRegister(session adminSession) bool {
	return session.access == accessFull || session.access == accessEnroll && a.store.count() == 0
}

// mayTry limits how often one address can try to get in.
func (a *admin) mayTry(w http.ResponseWriter, r *http.Request) bool {
	ip := clientIP(r, a.relay.proxies)
	if a.attempts.blocked(ip) {
		fail(w, http.StatusTooManyRequests, "Too many attempts. Wait a minute.")
		return false
	}
	a.attempts.wrong(ip)
	return true
}

// session returns a copy of the session of a request, or an empty one.
func (a *admin) session(r *http.Request) (string, adminSession) {
	cookie, err := r.Cookie(adminCookie)
	if err != nil {
		return "", adminSession{}
	}
	a.mu.Lock()
	defer a.mu.Unlock()
	session := a.sessions[cookie.Value]
	if session == nil || time.Now().After(session.expires) {
		delete(a.sessions, cookie.Value)
		return "", adminSession{}
	}
	return cookie.Value, *session
}

// start replaces the session of the browser with a new one.
func (a *admin) start(w http.ResponseWriter, r *http.Request, level access, lifetime time.Duration, ceremony *webauthn.SessionData) bool {
	old, _ := a.session(r)
	a.mu.Lock()
	defer a.mu.Unlock()
	delete(a.sessions, old)
	now := time.Now()
	if len(a.sessions) >= maxSessions {
		for token, session := range a.sessions {
			if now.After(session.expires) {
				delete(a.sessions, token)
			}
		}
		if len(a.sessions) >= maxSessions && level == accessNone {
			return false
		}
	}
	token := rand.Text()
	a.sessions[token] = &adminSession{access: level, expires: now.Add(lifetime), ceremony: ceremony}
	a.setCookie(w, token, int(lifetime.Seconds()))
	return true
}

func (a *admin) endAll() {
	a.mu.Lock()
	defer a.mu.Unlock()
	clear(a.sessions)
}

func (a *admin) setCeremony(token string, ceremony *webauthn.SessionData) {
	a.mu.Lock()
	defer a.mu.Unlock()
	if session := a.sessions[token]; session != nil {
		session.ceremony = ceremony
	}
}

func (a *admin) takeCeremony(token string) *webauthn.SessionData {
	a.mu.Lock()
	defer a.mu.Unlock()
	session := a.sessions[token]
	if session == nil {
		return nil
	}
	ceremony := session.ceremony
	session.ceremony = nil
	return ceremony
}

func (a *admin) setCookie(w http.ResponseWriter, token string, maxAge int) {
	http.SetCookie(w, &http.Cookie{
		Name: adminCookie, Value: token, Path: adminPath, MaxAge: maxAge,
		HttpOnly: true, Secure: a.secure, SameSite: http.SameSiteStrictMode,
	})
}

// explain adds what the library keeps apart from the error itself.
func explain(err error) string {
	if err == nil {
		return "the passkey may have been copied"
	}
	var detailed *protocol.Error
	if errors.As(err, &detailed) && detailed.DevInfo != "" {
		return err.Error() + " (" + detailed.DevInfo + ")"
	}
	return err.Error()
}

func writeJSON(w http.ResponseWriter, value any) {
	w.Header().Set("Content-Type", "application/json")
	_ = json.NewEncoder(w).Encode(value)
}

func fail(w http.ResponseWriter, status int, message string) {
	w.Header().Set("Content-Type", "application/json")
	w.WriteHeader(status)
	_ = json.NewEncoder(w).Encode(map[string]string{"error": message})
}
