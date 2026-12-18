output "cognito_user_pool_id" {
  description = "Cognito__UserPoolId for the BFF"
  value       = aws_cognito_user_pool.this.id
}

output "cognito_client_id" {
  description = "Cognito__ClientId for the BFF and COGNITO_CLIENT_ID in the web config.json"
  value       = aws_cognito_user_pool_client.web.id
}

output "cognito_domain" {
  description = "COGNITO_DOMAIN in the web config.json"
  value       = "https://${aws_cognito_user_pool_domain.this.domain}.auth.${var.region}.amazoncognito.com"
}

output "images_bucket" {
  description = "S3__BucketName for the Inventory service"
  value       = aws_s3_bucket.images.bucket
}

output "dynamodb_tables" {
  value = { for name, t in aws_dynamodb_table.this : name => t.name }
}

output "iam_users" {
  description = "Create an access key for each (see README), then store it in Vault"
  value = {
    inventory = aws_iam_user.inventory.name
    payment   = aws_iam_user.payment.name
  }
}
