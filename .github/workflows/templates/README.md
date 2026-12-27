# Build and Deploy Container App (v1)

This reusable GitHub Actions workflow template automates the process of building, tagging, and deploying a Docker container application to Azure Container Apps. It enforces semantic versioning and performs post-deployment revision readiness validation.

## Features

*   **Semantic Versioning:** Automatically calculates the next patch version based on Git tags (e.g., `v1.0.0` -> `v1.0.1`).
*   **Git Tagging:** Creates and pushes a new Git tag for each release.
*   **Docker Build & Push:** Builds the Docker image and pushes it to the GitHub Container Registry (GHCR) with the new version tag.
*   **Sequential Deployment:** Deploys to environments (e.g., Dev -> QA -> Prod) sequentially.
*   **Dynamic Configuration:** Resolves Azure Resource Group and Container App names dynamically from Azure App Configuration.
*   **Revision Checks:** Validates that the ready revision is running the image deployed by this job and has started, including idle scale-to-zero after a successful start.

## Workflow Steps

1.  **Calculate Version:**
    *   Finds the latest Git tag.
    *   Validates it against strict SemVer (`vMAJOR.MINOR.PATCH`).
    *   Increments the `PATCH` version.
2.  **Tag Repository:**
    *   Creates a new Git tag (e.g., `v1.0.2`).
    *   Pushes the tag to the remote repository.
3.  **Build & Push:**
    *   Logs in to GHCR.
    *   Builds the Docker image using the provided `dockerfile` path.
    *   Tags the image with the calculated version.
    *   Pushes the image to the registry.
4.  **Deploy (Per Environment):**
    *   Logs in to Azure via OIDC.
    *   Resolves configuration variables (`RESOURCE_GROUP`, `CONTAINER_APP_NAME`) from Azure App Configuration using standard naming conventions.
    *   Deploys the specific image version to the Azure Container App.
5.  **Validate Revision:**
    *   Polls the container app until the latest revision is the ready revision.
    *   Requires the ready revision image to match the image deployed by this job.
    *   Requires the new revision to be provisioned, active, and running, or scaled to zero after it has started.
    *   Fails immediately when the revision provisioning or activation fails.
    *   Fails on timeout if the deployed revision never becomes ready or never runs the requested image.

## Sequence Diagram

```mermaid
sequenceDiagram
    autonumber
    participant GH as GitHub Actions
    participant Git as Git
    participant Reg as Container Registry
    participant AzConf as Azure App Configuration
    participant AzCA as Container App

    GH->>Git: Checkout code
    GH->>Git: Describe latest tag (semver validation)
    GH->>Git: Create & push annotated tag
    GH->>Reg: Login to registry
    GH->>GH: Extract Docker metadata
    GH->>GH: Build image with version tag
    GH->>Reg: Push versioned image

    GH->>GH: Lowercase image name
    GH->>AzConf: Login to Azure
    GH->>AzConf: Resolve environment-specific App Config<br/>(resource group, container app name)
    AzConf-->>GH: Return config values
    GH->>AzCA: Deploy new image to Container App

    loop Revision Check (with retries)
        GH->>AzCA: Query latest revision, ready revision, image, and running state
        alt Ready, requested image, and running or scaled to zero
            AzCA-->>GH: ✓ Started
        else Failed provisioning or activation
            AzCA-->>GH: ✗ Failed
        else Timeout/Error
            AzCA-->>GH: Retry or fail
        end
    end
```

## Inputs

| Name | Type | Required | Description |
| :--- | :--- | :--- | :--- |
| `componentName` | `string` | **Yes** | Global component name (e.g., `PLATFORM`). Used for variable resolution. |
| `serviceName` | `string` | **Yes** | Global service name (e.g., `API`). Used for variable resolution. |
| `dockerfile` | `string` | **Yes** | Path to the Dockerfile (e.g., `src/WebApi/Dockerfile`). |
| `environments` | `json` | **Yes** | JSON array of environment objects. Example: `[{"name":"dev","region":"eastus"}]`. |

## Secrets

| Name | Description |
| :--- | :--- |
| `AZURE_CLIENT_ID` | Client ID for Azure OIDC login. |
| `AZURE_TENANT_ID` | Tenant ID for Azure OIDC login. |
| `AZURE_SUBSCRIPTION_ID` | Subscription ID for Azure OIDC login. |
| `AZURE_APP_CONFIGURATION_NAME` | Name of the Azure App Configuration store to resolve variables from. |

## Usage Example

```yaml
jobs:
  deploy-platform:
    uses: ./.github/workflows/templates/build-and-deploy-container-app-v1.yml
    with:
      componentName: "PLATFORM"
      serviceName: "API"
      dockerfile: "src/WebApi/Dockerfile"
      environments: |
        [
          {
            "name": "dev",
            "region": "eastus"
          },
          {
            "name": "qa",
            "region": "eastus"
          }
        ]
    secrets: inherit
```