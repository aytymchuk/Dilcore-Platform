# Must stay compatible with GNU Make 3.81, which macOS ships.
SPA_DIR := src/Web/WebApp.Spa
BFF_PROJECT := src/Web/WebApp.Bff/WebApp.Bff.csproj
BFF_TEST_PROJECT := tests/Web/WebApp.Bff.Tests/WebApp.Bff.Tests.csproj

.PHONY: setup dev

setup:
	npm ci --prefix $(SPA_DIR)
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