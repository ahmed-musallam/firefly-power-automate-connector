#!/usr/bin/env bash
# Power Automate custom connector – validate and create/update via paconn CLI
# Prereqs: pip install paconn; paconn login
# Populate connector/apiDefinition.swagger.json with your API (OpenAPI 2.0 / Swagger).
# Set connector/settings.json: environment (required), connectorId (required for update).

set -e
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
CONNECTOR_DIR="$(cd "$SCRIPT_DIR/../connector" && pwd)"
SETTINGS="$CONNECTOR_DIR/settings.json"

if ! command -v paconn &> /dev/null; then
  echo "paconn not found. Install with: pip install paconn"
  exit 1
fi

cd "$CONNECTOR_DIR"

echo "Validating API definition..."
paconn validate --api-def apiDefinition.swagger.json

echo ""
echo "Create or update connector (paconn will prompt for environment/connector ID if not in settings.json)."
if [[ -f "$SETTINGS" ]] && grep -qE '"connectorId": "[^"]+"' "$SETTINGS" 2>/dev/null; then
  echo "Updating existing connector..."
  paconn update -s "$SETTINGS"
else
  echo "Creating new custom connector..."
  paconn create -s "$SETTINGS"
  echo ""
  echo "After create, add the new connector ID to connector/settings.json (connectorId) for future updates."
fi
