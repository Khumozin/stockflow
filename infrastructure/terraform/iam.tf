# One IAM user per service that talks to AWS, each limited to its own tables (and, for Inventory, the images
# bucket). The BFF needs no AWS access at all. No access keys are created here: keys created by Terraform end up in
# the state file in plain text. Create them yourself and put them in Vault (see README).

locals {
  table_arn = { for name, t in aws_dynamodb_table.this : name => t.arn }

  table_actions = [
    "dynamodb:GetItem",
    "dynamodb:PutItem",
    "dynamodb:UpdateItem",
    "dynamodb:DeleteItem",
    "dynamodb:Query",
    "dynamodb:Scan",
    "dynamodb:ConditionCheckItem", # used inside TransactWriteItems
  ]
}

# ---- Inventory
data "aws_iam_policy_document" "inventory" {
  statement {
    sid     = "InventoryTables"
    actions = local.table_actions
    resources = concat(
      [for n in ["suppliers", "products", "stock-movements"] : local.table_arn[n]],
      ["${local.table_arn["stock-movements"]}/index/*"],
    )
  }

  statement {
    sid       = "ProductImagesObjects"
    actions   = ["s3:GetObject", "s3:PutObject", "s3:DeleteObject"]
    resources = ["${aws_s3_bucket.images.arn}/products/*"]
  }

  # Without ListBucket, S3 answers 403 instead of 404 for a missing key, so confirming an upload that never
  # happened would look like a permissions error instead of "image not found".
  statement {
    sid       = "ListProductImages"
    actions   = ["s3:ListBucket"]
    resources = [aws_s3_bucket.images.arn]

    condition {
      test     = "StringLike"
      variable = "s3:prefix"
      values   = ["products/*"]
    }
  }
}

resource "aws_iam_user" "inventory" {
  name = "stockflow-inventory"
}

resource "aws_iam_user_policy" "inventory" {
  name   = "stockflow-inventory"
  user   = aws_iam_user.inventory.name
  policy = data.aws_iam_policy_document.inventory.json
}

# ---- Payment
data "aws_iam_policy_document" "payment" {
  statement {
    sid     = "PaymentTables"
    actions = local.table_actions
    resources = [
      local.table_arn["payments"],
      "${local.table_arn["payments"]}/index/*",
    ]
  }
}

resource "aws_iam_user" "payment" {
  name = "stockflow-payment"
}

resource "aws_iam_user_policy" "payment" {
  name   = "stockflow-payment"
  user   = aws_iam_user.payment.name
  policy = data.aws_iam_policy_document.payment.json
}
