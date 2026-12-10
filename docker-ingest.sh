#!/bin/bash

# sudo docker compose build
git pull
docker compose run --rm ms2ex-file-ingest --drop-data "$@"
