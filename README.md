# firefly-power-automate-connector

Power Automate custom connector for Firefly. Uses the [paconn CLI](https://learn.microsoft.com/en-gb/connectors/custom-connectors/paconn-cli) to validate and deploy from an OpenAPI (Swagger 2.0) definition.

## Setup

1. **Python 3.5+** and install paconn:
   ```bash
   pip install paconn
   ```

2. **Log in** to Power Platform (once):
   ```bash
   paconn login
   ```

3. **Populate the Swagger spec**  
   Edit `connector/apiDefinition.swagger.json` with your API. It must be **OpenAPI 2.0 (Swagger)**; the file is currently a minimal placeholder.

4. **Configure settings** (optional)  
   In `connector/settings.json` set:
   - `environment` – Power Platform environment GUID (required for create/update)
   - `connectorId` – existing connector ID (required only for **update**; leave empty for first create)

## Deploy

From the repo root:

```bash
./scripts/init-connector.sh
```

The script will:

1. Validate `connector/apiDefinition.swagger.json`
2. **Create** a new custom connector (if `connectorId` is empty in settings), or **update** the existing one

After the first create, copy the returned connector ID into `connector/settings.json` as `connectorId` so future runs perform an update.

## Connector layout

| File | Purpose |
|------|--------|
| `connector/apiDefinition.swagger.json` | OpenAPI 2.0 definition (Firefly API) |
| `connector/apiProperties.json` | Brand color, connection parameters, setheader policies |
| `connector/script.csx` | IMS Server-To-Server auth: gets token, adds `Authorization` and `x-api-key` |
| `connector/settings.json` | paconn settings (environment, connectorId, paths) |

## Authentication (script)

The Firefly API uses **Adobe IMS Server-To-Server** (client credentials), which custom connectors don’t support natively. `connector/script.csx`:

1. Reads **clientId**, **clientSecret**, and **scopes** from the connection (injected as headers by policy templates).
2. Calls `https://ims-na1.adobelogin.com/ims/token/v3` with `grant_type=client_credentials`.
3. Adds **Authorization: Bearer &lt;token&gt;** and **x-api-key: &lt;clientId&gt;** to each request and forwards to the Firefly API.

When creating a connection in Power Automate, set the three connection parameters (Client ID, Client Secret, Scopes). Scopes are typically something like `openid AdobeID firefly_api`.

## References

- [Create a custom connector with the CLI](https://learn.microsoft.com/en-gb/connectors/custom-connectors/paconn-cli)
- [Define OpenAPI definition](https://learn.microsoft.com/en-us/connectors/custom-connectors/define-openapi-definition)
- [OpenAPI extensions for custom connectors](https://learn.microsoft.com/en-us/connectors/custom-connectors/openapi-extensions)
- [Write code in a custom connector](https://learn.microsoft.com/en-us/connectors/custom-connectors/write-code)
