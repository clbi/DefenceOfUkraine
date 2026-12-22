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
	flag.Parse()
	address := env("RELAY_LISTEN", ":8080")
	if *check {
		os.Exit(healthcheck(address))
	}

	proxies, err := parsePrefixes(env("RELAY_TRUSTED_PROXIES", defaultTrustedProxies))
	if err != nil {
		log.Fatalf("RELAY_TRUSTED_PROXIES: %v", err)
	}
	relay := newRelay(defaultLimits, proxies)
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
