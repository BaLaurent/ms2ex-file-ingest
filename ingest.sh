#!/bin/bash

# sudo docker compose build
#sudo docker compose run --rm ms2ex-file-ingest
dotnet run --project src/ -- "$@"
