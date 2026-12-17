#!/bin/sh
# One-shot local bootstrap: creates DynamoDB Local tables and the MinIO bucket. Safe to re-run.
set -eu

echo "Creating DynamoDB tables at ${DYNAMODB_SERVICE_URL}"
for file in /tables/*.json; do
  name=$(basename "$file" .json)
  aws dynamodb create-table --endpoint-url "$DYNAMODB_SERVICE_URL" --cli-input-json "file://$file" >/dev/null 2>&1 \
    && echo "  created $name" || echo "  $name already exists"
done

echo "Creating bucket ${S3_BUCKET} at ${S3_SERVICE_URL}"
aws s3api create-bucket --endpoint-url "$S3_SERVICE_URL" --bucket "$S3_BUCKET" >/dev/null 2>&1 || true
# Real S3 gets bucket CORS from infrastructure/aws/s3. MinIO has no bucket CORS API; it reads
# MINIO_API_CORS_ALLOW_ORIGIN from the compose file instead, so this is best-effort.
aws s3api put-bucket-cors --endpoint-url "$S3_SERVICE_URL" --bucket "$S3_BUCKET" \
  --cors-configuration '{"CORSRules":[{"AllowedOrigins":["http://localhost:4200","http://localhost:8080"],"AllowedMethods":["PUT","GET"],"AllowedHeaders":["*"],"ExposeHeaders":["ETag"]}]}' \
  >/dev/null 2>&1 || echo "  bucket CORS API not supported here (expected on MinIO)"
echo "Local init complete."
