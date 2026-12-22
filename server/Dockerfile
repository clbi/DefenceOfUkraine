FROM golang:1.27-alpine AS build
WORKDIR /src
COPY go.mod go.sum ./
RUN go mod download
COPY *.go ./
COPY web ./web
RUN mkdir /data && CGO_ENABLED=0 go build -trimpath -ldflags="-s -w" -o /relay .

# Which country an address belongs to. Public domain (PDDL), new every day.
ADD https://github.com/sapics/ip-location-db/releases/download/latest/user-country.mmdb /countries.mmdb

FROM scratch
# The server does not need these, but Proxmox does to make a container from the image.
COPY --from=build /etc/passwd /etc/group /etc/
COPY --from=build /relay /relay
COPY --from=build --chmod=444 /countries.mmdb /countries.mmdb
# A new volume gets the owner of this folder, so that the server can write to it.
COPY --from=build --chown=65534:65534 /data /data
VOLUME /data
USER 65534:65534
EXPOSE 8080
HEALTHCHECK --interval=30s --timeout=5s CMD ["/relay", "-healthcheck"]
ENTRYPOINT ["/relay"]
