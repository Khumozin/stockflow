# Product images bucket

One private bucket owned by the Inventory service. No CloudFront, no public access.

```sh
export AWS_REGION=af-south-1
aws s3api create-bucket --bucket stockflow-product-images \
  --create-bucket-configuration LocationConstraint=$AWS_REGION
aws s3api put-public-access-block --bucket stockflow-product-images \
  --public-access-block-configuration BlockPublicAcls=true,IgnorePublicAcls=true,BlockPublicPolicy=true,RestrictPublicBuckets=true
aws s3api put-bucket-encryption --bucket stockflow-product-images \
  --server-side-encryption-configuration '{"Rules":[{"ApplyServerSideEncryptionByDefault":{"SSEAlgorithm":"AES256"}}]}'
aws s3api put-bucket-cors --bucket stockflow-product-images --cors-configuration file://cors.json
aws s3api put-bucket-policy --bucket stockflow-product-images --policy file://bucket-policy.json
```

`cors.json` allows `PUT` and `GET` only from the web origin. Edit `AllowedOrigins` for other environments.

## IAM

The homelab has no IAM roles for service accounts, so each service uses its own IAM user with a
least-privilege policy and access keys stored in Vault (never in config files or images).

```sh
aws iam create-user --user-name stockflow-inventory
aws iam put-user-policy --user-name stockflow-inventory \
  --policy-name stockflow-inventory --policy-document file://iam-inventory-policy.json
aws iam create-access-key --user-name stockflow-inventory   # store in Vault: secret/stockflow/inventory
```

Presigned URLs carry the signer's permissions, so the Inventory user needs `s3:PutObject` and `s3:GetObject`
on `products/*` and nothing more.
