#!/bin/bash

# Azure deployment script
set -e

echo "Starting deployment..."

# Restore and build
dotnet restore
dotnet build --configuration Release

# Publish to deployment folder
dotnet publish --configuration Release --output $DEPLOYMENT_TARGET

echo "Deployment complete!"
