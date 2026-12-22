package main

import (
	"crypto/rand"
	"encoding/json"
	"errors"
	"fmt"
	"io/fs"
	"os"
	"path/filepath"
	"slices"
	"sync"

	"github.com/go-webauthn/webauthn/webauthn"
)

// passkeyStore keeps the passkeys of the admin in one small file.
type passkeyStore struct {
	path string

	mu   sync.Mutex
	data passkeyFile
}

type passkeyFile struct {
	UserID   []byte                `json:"userId"`
	Passkeys []webauthn.Credential `json:"passkeys"`
}

// openPasskeys reads the file, or prepares a new one. A damaged file is an error and never the
// same as no file, because without passkeys the password would work again.
func openPasskeys(folder string) (*passkeyStore, error) {
	s := &passkeyStore{path: filepath.Join(folder, "passkeys.json")}
	content, err := os.ReadFile(s.path)
	switch {
	case errors.Is(err, fs.ErrNotExist):
		s.data.UserID = make([]byte, 32)
		_, _ = rand.Read(s.data.UserID)
		// Saving now shows at once whether the folder can be written to.
		return s, s.save(s.data)
	case err != nil:
		return nil, err
	}
	if err := json.Unmarshal(content, &s.data); err != nil || len(s.data.UserID) == 0 {
		return nil, fmt.Errorf("%s is damaged: %v", s.path, err)
	}
	return s, nil
}

// resetPasskeys forgets all passkeys, so that the password works once more.
func resetPasskeys(folder string) error {
	err := os.Remove(filepath.Join(folder, "passkeys.json"))
	if errors.Is(err, fs.ErrNotExist) {
		return nil
	}
	return err
}

func (s *passkeyStore) count() int {
	s.mu.Lock()
	defer s.mu.Unlock()
	return len(s.data.Passkeys)
}

func (s *passkeyStore) user() adminUser {
	s.mu.Lock()
	defer s.mu.Unlock()
	return adminUser{passkeyFile{UserID: s.data.UserID, Passkeys: slices.Clone(s.data.Passkeys)}}
}

// add saves another passkey. With onlyFirst it refuses when there already is one.
func (s *passkeyStore) add(credential webauthn.Credential, onlyFirst bool) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	if onlyFirst && len(s.data.Passkeys) > 0 {
		return errors.New("somebody else registered the first passkey")
	}
	changed := s.data
	changed.Passkeys = append(slices.Clone(s.data.Passkeys), credential)
	return s.change(changed)
}

// update saves what a login changed, such as the counter of the passkey.
func (s *passkeyStore) update(credential webauthn.Credential) error {
	s.mu.Lock()
	defer s.mu.Unlock()
	changed := s.data
	changed.Passkeys = slices.Clone(s.data.Passkeys)
	for i, old := range changed.Passkeys {
		if slices.Equal(old.ID, credential.ID) {
			changed.Passkeys[i] = credential
		}
	}
	return s.change(changed)
}

func (s *passkeyStore) change(data passkeyFile) error {
	if err := s.save(data); err != nil {
		return err
	}
	s.data = data
	return nil
}

func (s *passkeyStore) save(data passkeyFile) error {
	content, err := json.MarshalIndent(data, "", "  ")
	if err != nil {
		return err
	}
	// Written beside the old file first, so that a power cut cannot leave half a file.
	temporary := s.path + ".new"
	if err := os.WriteFile(temporary, content, 0o600); err != nil {
		return err
	}
	return os.Rename(temporary, s.path)
}

// adminUser is the only user there is.
type adminUser struct{ passkeyFile }

func (u adminUser) WebAuthnID() []byte                         { return u.UserID }
func (u adminUser) WebAuthnName() string                       { return "admin" }
func (u adminUser) WebAuthnDisplayName() string                { return "Relay admin" }
func (u adminUser) WebAuthnCredentials() []webauthn.Credential { return u.Passkeys }
