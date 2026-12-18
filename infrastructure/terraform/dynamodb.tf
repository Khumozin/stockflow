# The table definitions are the same JSON files that docker compose and the AWS CLI instructions use
# (infrastructure/aws/dynamodb), so there is one source of truth for keys and indexes.

locals {
  table_files = toset(["suppliers", "products", "stock-movements", "payments"])

  tables = {
    for name in local.table_files :
    name => jsondecode(file("${path.module}/../aws/dynamodb/${name}.json"))
  }
}

resource "aws_dynamodb_table" "this" {
  for_each = local.tables

  name         = each.value.TableName
  billing_mode = each.value.BillingMode # PAY_PER_REQUEST

  # The first hash key and the optional range key of the table itself.
  hash_key  = one([for k in each.value.KeySchema : k.AttributeName if k.KeyType == "HASH"])
  range_key = try(one([for k in each.value.KeySchema : k.AttributeName if k.KeyType == "RANGE"]), null)

  dynamic "attribute" {
    for_each = each.value.AttributeDefinitions
    content {
      name = attribute.value.AttributeName
      type = attribute.value.AttributeType
    }
  }

  dynamic "global_secondary_index" {
    for_each = try(each.value.GlobalSecondaryIndexes, [])
    content {
      name            = global_secondary_index.value.IndexName
      projection_type = global_secondary_index.value.Projection.ProjectionType
      hash_key        = one([for k in global_secondary_index.value.KeySchema : k.AttributeName if k.KeyType == "HASH"])
      range_key       = try(one([for k in global_secondary_index.value.KeySchema : k.AttributeName if k.KeyType == "RANGE"]), null)
    }
  }

  point_in_time_recovery {
    enabled = var.point_in_time_recovery
  }

  server_side_encryption {
    enabled = true # AWS-owned key: no extra cost; switch to a customer-managed key if required
  }

  deletion_protection_enabled = var.protect_data
}
