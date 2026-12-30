//
//  btls-key.c
//  MonoBtls
//
//  Created by Martin Baulig on 3/7/16.
//  Copyright © 2016 Xamarin. All rights reserved.
//

#include "btls-key.h"

EVP_PKEY *
mono_btls_key_new ()
{
	return EVP_PKEY_new ();
}

void
mono_btls_key_free (EVP_PKEY *pkey)
{
	EVP_PKEY_free (pkey);
}

EVP_PKEY *
mono_btls_key_up_ref (EVP_PKEY *pkey)
{
	return EVP_PKEY_up_ref (pkey);
}

int
mono_btls_key_get_bits (EVP_PKEY *pkey)
{
	return EVP_PKEY_bits (pkey);
}

int
mono_btls_key_is_rsa (EVP_PKEY *pkey)
{
	return pkey->type == EVP_PKEY_RSA;
}

int
mono_btls_key_assign_rsa_private_key (EVP_PKEY *pkey, uint8_t *der_data, int der_length)
{
	RSA *rsa;

	rsa = RSA_private_key_from_bytes (der_data, der_length);
	if (!rsa)
		return 0;

	return EVP_PKEY_assign_RSA (pkey, rsa);
}

int
mono_btls_key_get_bytes (EVP_PKEY *pkey, uint8_t **buffer, int *size, int include_private_bits)
{
	size_t len;
	RSA *rsa;
	int ret;

	*size = 0;
	*buffer = NULL;

	if (pkey->type != EVP_PKEY_RSA)
		return 0;

	rsa = EVP_PKEY_get1_RSA (pkey);
	if (!rsa)
		return 0;

	if (include_private_bits)
		ret = RSA_private_key_to_bytes (buffer, &len, rsa);
	else
		ret = RSA_public_key_to_bytes (buffer, &len, rsa);

	RSA_free (rsa);

	if (ret != 1)
		return 0;

	*size = (int)len;
	return 1;
}

// The private key as a big endian number that is as long as the order of the curve.
int
mono_btls_key_get_ec_private_key (EVP_PKEY *pkey, uint8_t **buffer, int *size)
{
	const EC_KEY *key;
	const BIGNUM *number;
	size_t len;

	*size = 0;
	*buffer = NULL;

	if (pkey->type != EVP_PKEY_EC)
		return 0;

	key = pkey->pkey.ec;
	number = EC_KEY_get0_private_key (key);
	if (!number)
		return 0;

	len = BN_num_bytes (EC_GROUP_get0_order (EC_KEY_get0_group (key)));
	*buffer = OPENSSL_malloc (len);
	if (!*buffer)
		return 0;
	if (!BN_bn2bin_padded (*buffer, len, number)) {
		OPENSSL_free (*buffer);
		*buffer = NULL;
		return 0;
	}

	*size = (int)len;
	return 1;
}

// Joins a private key to its public key.  Returns NULL when they do not go together.
EVP_PKEY *
mono_btls_key_new_ec_private_key (EVP_PKEY *public_key, const uint8_t *data, int size)
{
	EC_KEY *key;
	BIGNUM *number;
	EVP_PKEY *ret = NULL;

	if (public_key->type != EVP_PKEY_EC)
		return NULL;

	key = EC_KEY_dup (public_key->pkey.ec);
	number = BN_bin2bn (data, size, NULL);
	// EC_KEY_check_key () computes the public key again and compares it.
	if (key && number && EC_KEY_set_private_key (key, number) && EC_KEY_check_key (key)) {
		ret = EVP_PKEY_new ();
		if (ret && !EVP_PKEY_set1_EC_KEY (ret, key)) {
			EVP_PKEY_free (ret);
			ret = NULL;
		}
	}
	EC_KEY_free (key);
	BN_clear_free (number);
	if (!ret)
		ERR_clear_error ();
	return ret;
}
