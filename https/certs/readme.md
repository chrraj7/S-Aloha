Put the server's certificate and key here (`server.pem`, `key.pem`) if you want
neither Caddy's internal authority nor Let's Encrypt, then start with
`S_ALOHA_TLS="/certs/server.pem /certs/key.pem"`. See
[operations § HTTPS](../../docs/reference/operations.md#https).
The `*.pem` and `*.key` files of this folder are never committed.
