resource "aws_cognito_user_pool" "this" {
  name = "stockflow"

  # Admins create users. There is no self sign-up.
  admin_create_user_config {
    allow_admin_create_user_only = true
  }

  # Plain usernames, not emails: the BFF forwards the username so Inventory can record who moved stock.
  username_configuration {
    case_sensitive = false
  }

  password_policy {
    minimum_length                   = 12
    require_lowercase                = true
    require_uppercase                = true
    require_numbers                  = true
    require_symbols                  = true
    temporary_password_validity_days = 7
  }

  account_recovery_setting {
    recovery_mechanism {
      name     = "admin_only"
      priority = 1
    }
  }

  mfa_configuration = "OFF"

  deletion_protection = var.protect_data ? "ACTIVE" : "INACTIVE"
}

resource "aws_cognito_user_group" "admin" {
  user_pool_id = aws_cognito_user_pool.this.id
  name         = "Admin"
  description  = "Manage products, suppliers, stock and payments"
}

resource "aws_cognito_user_group" "staff" {
  user_pool_id = aws_cognito_user_pool.this.id
  name         = "Staff"
  description  = "View products and record stock decreases"
}

# A public client: the browser cannot keep a secret, so there is none and PKCE protects the code flow.
resource "aws_cognito_user_pool_client" "web" {
  name         = "stockflow-web"
  user_pool_id = aws_cognito_user_pool.this.id

  generate_secret = false

  allowed_oauth_flows_user_pool_client = true
  allowed_oauth_flows                  = ["code"]
  allowed_oauth_scopes                 = ["openid", "email", "profile"]
  supported_identity_providers         = ["COGNITO"]

  callback_urls = [for o in var.web_origins : "${o}/auth/callback"]
  logout_urls   = [for o in var.web_origins : "${o}/login"]

  # Sign-in happens on the hosted page, so the app needs no direct password flows. Only refresh.
  explicit_auth_flows = ["ALLOW_REFRESH_TOKEN_AUTH"]

  prevent_user_existence_errors = "ENABLED"
  enable_token_revocation       = true

  access_token_validity  = 60
  id_token_validity      = 60
  refresh_token_validity = 30
  token_validity_units {
    access_token  = "minutes"
    id_token      = "minutes"
    refresh_token = "days"
  }
}

resource "aws_cognito_user_pool_domain" "this" {
  domain       = var.cognito_domain_prefix
  user_pool_id = aws_cognito_user_pool.this.id
}
