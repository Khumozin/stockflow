terraform {
  required_version = ">= 1.6"

  required_providers {
    aws = {
      source  = "hashicorp/aws"
      version = "~> 6.0"
    }
  }

  # State is local by default. For anything shared, move it to a private, versioned S3 bucket with
  # locking, for example:
  #
  # backend "s3" {
  #   bucket       = "<your-terraform-state-bucket>"
  #   key          = "stockflow/terraform.tfstate"
  #   region       = "af-south-1"
  #   use_lockfile = true
  #   encrypt      = true
  # }
}

provider "aws" {
  region = var.region

  default_tags {
    tags = {
      Project   = "stockflow"
      ManagedBy = "terraform"
    }
  }
}
