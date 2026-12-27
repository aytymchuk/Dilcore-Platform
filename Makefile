# Must stay compatible with GNU Make 3.81, which macOS ships.
SPA_DIR := src/Web/WebApp.Spa
BFF_PROJECT := src/Web/WebApp.Bff/WebApp.Bff.csproj
BFF_TEST_PROJECT := tests/Web/WebApp.Bff.Tests/WebApp.Bff.Tests.csproj
DOCKERFILE := src/Web/WebApp.Bff/Dockerfile
# The image and its only container share this name.
DOCKER_NAME := dilcore-webapp
DOCKER_PORT := 7200
CERT_DIR := .certs
CERT := $(CERT_DIR)/localhost.pem
CERT_KEY := $(CERT_DIR)/localhost.key

.PHONY: setup dev lint test check docker-build docker-run docker-logs docker-stop docker-smoke

setup:
	npm ci --prefix $(SPA_DIR)
	npm run setup:browsers --prefix $(SPA_DIR)
	dotnet restore $(BFF_PROJECT)
	dotnet restore $(BFF_TEST_PROJECT)
	dotnet dev-certs https --trust || echo "Warning: the HTTPS certificate is not fully trusted, so the browser may warn. See https://aka.ms/dev-certs-trust"

# Background jobs of a non-interactive shell ignore Ctrl+C, so the trap stops the process group.
dev:
	@trap 'trap "" INT TERM; kill 0; wait' INT TERM; \
	npm run dev --prefix $(SPA_DIR) & spa=$$!; \
	dotnet run --project $(BFF_PROJECT) --launch-profile https & bff=$$!; \
	status=0; \
	wait $$spa || status=1; \
	wait $$bff || status=1; \
	exit $$status

lint:
	npm run lint --prefix $(SPA_DIR)
	dotnet format $(BFF_PROJECT) --verify-no-changes
	dotnet format $(BFF_TEST_PROJECT) --verify-no-changes

test:
	npm test --prefix $(SPA_DIR)
	dotnet test $(BFF_TEST_PROJECT)

# CI runs this target, so a check added here also runs on pull requests.
check: lint test
	npm run build --prefix $(SPA_DIR)
	python3 tools/check-whitespace.py

docker-build:
	docker build -f $(DOCKERFILE) -t $(DOCKER_NAME) .

# The key has no password and the container's user must read it, so only the folder protects it.
# Delete the folder to export the certificate again.
$(CERT):
	mkdir -p $(CERT_DIR)
	chmod 700 $(CERT_DIR)
	dotnet dev-certs https --export-path $(CERT) --format Pem --no-password
	chmod 644 $(CERT) $(CERT_KEY)

# The old container goes first, so the port check only finds other apps.
docker-run: $(CERT)
	@test -f .env || { echo "Missing .env. Run: cp .env.example .env"; exit 1; }
	@docker rm -f $(DOCKER_NAME) >/dev/null 2>&1 || true
	@python3 -c 'import socket, sys; s = socket.socket(); sys.exit(s.connect_ex(("localhost", $(DOCKER_PORT))) == 0)' || { echo "Port $(DOCKER_PORT) is in use. Stop make dev or the Blazor app first."; exit 1; }
	docker run -d --name $(DOCKER_NAME) -p 127.0.0.1:$(DOCKER_PORT):$(DOCKER_PORT) --env-file .env \
		-e ASPNETCORE_HTTP_PORTS= -e ASPNETCORE_URLS=https://+:$(DOCKER_PORT) \
		-e ASPNETCORE_Kestrel__Certificates__Default__Path=/https/localhost.pem \
		-e ASPNETCORE_Kestrel__Certificates__Default__KeyPath=/https/localhost.key \
		-v "$(CURDIR)/$(CERT):/https/localhost.pem:ro" \
		-v "$(CURDIR)/$(CERT_KEY):/https/localhost.key:ro" \
		$(DOCKER_NAME)

docker-logs:
	docker logs $(DOCKER_NAME)

docker-stop:
	docker rm -f $(DOCKER_NAME)

# Needs a running container (make docker-run) and Chromium (make setup).
docker-smoke:
	NODE_PATH=$(SPA_DIR)/node_modules node tools/docker-smoke.cjs https://localhost:$(DOCKER_PORT) $(DOCKER_NAME)