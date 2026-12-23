// Command relay lets players meet without opening ports: the host of a match gets a short room
// code, and everyone connects outwards to this server, which passes the packets on.
package main

import (
	"context"
	"errors"
	"flag"
	"fmt"
	"log"
	"net/http"
	"os"
	"os/signal"
	"strings"
	"syscall"
	"time"
)

func main() {
	check := flag.Bool("healthcheck", false, "ask a running relay whether it is well, for Docker")
	reset := flag.Bool("reset-admin", false, "forget all passkeys, so that the password works once more; restart the relay afterwards")
	flag.Parse()
	address := env("RELAY_LISTEN", ":8080")
	folder := env("RELAY_DATA", "/data")
	if *reset {
		if err := resetPasskeys(folder); err != nil {
			log.Fatal(err)
		}
		fmt.Println("All passkeys are forgotten. Restart the relay, then log in with the password.")
		return
	}
	if *check {
		os.Exit(healthcheck(address))
	}

	proxies, err := parsePrefixes(env("RELAY_TRUSTED_PROXIES", defaultTrustedProxies))
	if err != nil {
		log.Fatalf("RELAY_TRUSTED_PROXIES: %v", err)
	}
	relay := newRelay(defaultLimits, proxies)
	// The relay is useful without the admin page, so a problem there does not stop it.
	if password := os.Getenv("RELAY_ADMIN_PASSWORD"); password == "" {
		log.Print("no RELAY_ADMIN_PASSWORD, so there is no admin page")
	} else if store, err := openPasskeys(folder); err != nil {
		log.Printf("no admin page: %v", err)
	} else if matches, err := openMatches(folder); err != nil {
		log.Printf("no admin page: %v", err)
	} else if err := newAdmin(relay, store, matches, env("RELAY_ADMIN_ORIGIN", "https://dou.tootit.se"), password); err != nil {
		log.Printf("no admin page: %v", err)
	}
	if relay.matches != nil {
		go relay.matches.keepForgetting(relay.context)
		if relay.countries, err = openCountries(env("RELAY_COUNTRIES", "/countries.mmdb")); err != nil {
			log.Printf("the statistics will not know countries: %v", err)
		}
	}
	server := &http.Server{
		Addr:              address,
		Handler:           relay,
		ReadHeaderTimeout: 10 * time.Second,
		IdleTimeout:       time.Minute,
		MaxHeaderBytes:    16 << 10,
	}
	stop, cancel := signal.NotifyContext(context.Background(), os.Interrupt, syscall.SIGTERM)
	defer cancel()
	go func() {
		<-stop.Done()
		relay.shutDown()
		deadline, done := context.WithTimeout(context.Background(), 3*time.Second)
		defer done()
		_ = server.Shutdown(deadline)
	}()
	log.Printf("relay listening on %s", address)
	if err := server.ListenAndServe(); !errors.Is(err, http.ErrServerClosed) {
		log.Fatal(err)
	}
}

func env(name, fallback string) string {
	if value := os.Getenv(name); value != "" {
		return value
	}
	return fallback
}

func healthcheck(address string) int {
	client := http.Client{Timeout: 3 * time.Second}
	response, err := client.Get("http://127.0.0.1" + address[strings.LastIndex(address, ":"):] + "/healthz")
	if err != nil {
		fmt.Println(err)
		return 1
	}
	defer response.Body.Close()
	if response.StatusCode != http.StatusOK {
		return 1
	}
	return 0
}
