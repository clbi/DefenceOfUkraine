FROM golang:1.27-alpine AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY *.go ./
COPY web ./web
RUN mkdir /data && CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /relay .

FROM scratch
COPY --from=build /relay /relay
# A new volume gets the owner of this folder, so that the server can write to it.
COPY --from=build --chown=65534:65534 /data /data
VOLUME /data
USER 65534:65534
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s CMD ["/relay", "-healthcheck"]
ENTRYPOINT ["/relay"]
