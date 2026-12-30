//
//  btls-pkcs12.c
//  MonoBtls
//
//  Created by Martin Baulig on 3/8/16.
//  Copyright © 2016 Xamarin. All rights reserved.
//

#include "btls-pkcs12.h"
#include <limits.h>
#include <openssl/bytestring.h>
#include <openssl/cipher.h>
#include <openssl/digest.h>
#include <openssl/err.h>
#include <openssl/evp.h>
#include <openssl/hmac.h>
#include <openssl/mem.h>
#include <openssl/x509.h>
#include <../crypto/bytestring/internal.h> // CBS_asn1_ber_to_der ()

#ifdef WIN32
#include <windows.h>
#endif

struct MonoBtlsPkcs12 {
	STACK_OF(X509) *certs;
	EVP_PKEY **keys;
	size_t num_keys;
	CRYPTO_refcount_t references;
};

// Passwords are marsahled directly in pinvokes from a SafePasswordHandle that uses different encoding
// depending on used PAL (SafePasswordHande.Unix.cs, SafePasswordHande.Windows.cs).
// On Unix:es, passwords are stored using Marshal.StringToHGlobalAnsi that can be passed directly to OpenSSL
// but on Windows passwords are stored using Marshal.StringToHGlobalUni, most likely because Windows Crypto API
// uses Unicode strings for passwords. Instead of changing this pattern (passing passwords as SafePasswordHandle
// throught pinvokes) at this particular call site convert things to UTF-8 before calling into OpenSSL.
#ifdef WIN32
static void
deallocate_btls_password (char *password)
{
	if (password) {
		memset (password, 0, strlen (password));
		free (password);
	}
}

static char *
allocate_btls_password (const void *password)
{
	char *buffer = NULL;
	int buffer_size = WideCharToMultiByte (CP_UTF8, 0, (PCWCH)password, -1, NULL, 0, NULL, NULL);
	if (buffer_size != 0) {
		buffer = malloc (buffer_size);
		if (buffer) {
			buffer [buffer_size - 1] = '\0';
			if (WideCharToMultiByte (CP_UTF8, 0, (PCWCH)password, -1, buffer, buffer_size, NULL, NULL) == 0) {
				// Failed to convert buffer.
				deallocate_btls_password (buffer);
				buffer = NULL;
			}
		}
	}

	return buffer;
}
#else
static void
deallocate_btls_password (char *password)
{
	return;
}

static char *
allocate_btls_password (const void *password)
{
	return (char *)password;
}
#endif

static void
free_keys (EVP_PKEY **keys, size_t num_keys);

MonoBtlsPkcs12 *
mono_btls_pkcs12_new (void)
{
	MonoBtlsPkcs12 *pkcs12 = (MonoBtlsPkcs12 *)OPENSSL_malloc (sizeof (MonoBtlsPkcs12));
	if (pkcs12 == NULL)
		return NULL;

	memset (pkcs12, 0, sizeof(MonoBtlsPkcs12));
	pkcs12->certs = sk_X509_new_null ();
	pkcs12->references = 1;
	return pkcs12;
}

int
mono_btls_pkcs12_get_count (MonoBtlsPkcs12 *pkcs12)
{
	return (int)sk_X509_num (pkcs12->certs);
}

X509 *
mono_btls_pkcs12_get_cert (MonoBtlsPkcs12 *pkcs12, int index)
{
	X509 *cert;

	if ((size_t)index >= sk_X509_num (pkcs12->certs))
		return NULL;
	cert = sk_X509_value (pkcs12->certs, index);
	if (cert)
		X509_up_ref (cert);
	return cert;
}

STACK_OF(X509) *
mono_btls_pkcs12_get_certs (MonoBtlsPkcs12 *pkcs12)
{
	return pkcs12->certs;
}

int
mono_btls_pkcs12_free (MonoBtlsPkcs12 *pkcs12)
{
	if (!CRYPTO_refcount_dec_and_test_zero (&pkcs12->references))
		return 0;

	sk_X509_pop_free (pkcs12->certs, X509_free);
	free_keys (pkcs12->keys, pkcs12->num_keys);
	OPENSSL_free (pkcs12);
	return 1;
}

MonoBtlsPkcs12 *
mono_btls_pkcs12_up_ref (MonoBtlsPkcs12 *pkcs12)
{
	CRYPTO_refcount_inc (&pkcs12->references);
	return pkcs12;
}

void
mono_btls_pkcs12_add_cert (MonoBtlsPkcs12 *pkcs12, X509 *x509)
{
	X509_up_ref (x509);
	sk_X509_push (pkcs12->certs, x509);
}

/*
 * PKCS#12 reader (RFC 7292).
 *
 * BoringSSL's PKCS12_get_key_and_certs () only knows files that have a MAC and that are encrypted
 * with the old algorithms.  This reader also handles PBES2 with any HMAC-SHA2 (RFC 8018), files that
 * have no MAC, keys that are not encrypted and files with several keys.
 */

#define MAX_DEPTH 8
#define MAX_ITERATIONS 100000000

typedef struct {
	const char *password;	// UTF-8, NULL if there is none
	uint8_t *bmp_password;	// big endian UTF-16 with a final zero, NULL if there is no password
	size_t bmp_password_len;
	int has_mac;
	STACK_OF(X509) *certs;
	EVP_PKEY **keys;
	size_t num_keys;
} Pkcs12Reader;

typedef struct {
	uint8_t oid_len;
	uint8_t oid [11];
	const EVP_CIPHER *(*cipher) (void);
	uint8_t key_len;
} Pkcs12Cipher;

typedef struct {
	uint8_t oid_len;
	uint8_t oid [9];
	const EVP_MD *(*md) (void);
} Pkcs12Digest;

static const uint8_t oid_data [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x07, 0x01 };
static const uint8_t oid_encrypted_data [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x07, 0x06 };
static const uint8_t oid_pbes2 [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x05, 0x0d };
static const uint8_t oid_pbkdf2 [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x05, 0x0c };
static const uint8_t oid_key_bag [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x0a, 0x01, 0x01 };
static const uint8_t oid_shrouded_key_bag [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x0a, 0x01, 0x02 };
static const uint8_t oid_cert_bag [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x0a, 0x01, 0x03 };
static const uint8_t oid_safe_contents_bag [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x0a, 0x01, 0x06 };
static const uint8_t oid_rsa_key [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x01, 0x01 };
static const uint8_t oid_ec_key [] = { 0x2a, 0x86, 0x48, 0xce, 0x3d, 0x02, 0x01 };
static const uint8_t oid_x509_certificate [] = { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x09, 0x16, 0x01 };

// The algorithms of RFC 7292, appendix C.
static const Pkcs12Cipher pbes1_ciphers [] = {
	{ 10, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x01, 0x01 }, EVP_rc4, 16 },
	{ 10, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x01, 0x02 }, EVP_rc4, 5 },
	{ 10, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x01, 0x03 }, EVP_des_ede3_cbc, 24 },
	{ 10, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x01, 0x04 }, EVP_des_ede_cbc, 16 },
	{ 10, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x01, 0x05 }, EVP_rc2_cbc, 16 },
	{ 10, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x01, 0x0c, 0x01, 0x06 }, EVP_rc2_40_cbc, 5 },
};

static const Pkcs12Cipher pbes2_ciphers [] = {
	{ 8, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x03, 0x07 }, EVP_des_ede3_cbc, 24 },
	{ 9, { 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x01, 0x02 }, EVP_aes_128_cbc, 16 },
	{ 9, { 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x01, 0x16 }, EVP_aes_192_cbc, 24 },
	{ 9, { 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x01, 0x2a }, EVP_aes_256_cbc, 32 },
};

static const Pkcs12Digest digests [] = {
	{ 5, { 0x2b, 0x0e, 0x03, 0x02, 0x1a }, EVP_sha1 },
	{ 9, { 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x02, 0x01 }, EVP_sha256 },
	{ 9, { 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x02, 0x02 }, EVP_sha384 },
	{ 9, { 0x60, 0x86, 0x48, 0x01, 0x65, 0x03, 0x04, 0x02, 0x03 }, EVP_sha512 },
};

static const Pkcs12Digest hmacs [] = {
	{ 8, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x02, 0x07 }, EVP_sha1 },
	{ 8, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x02, 0x09 }, EVP_sha256 },
	{ 8, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x02, 0x0a }, EVP_sha384 },
	{ 8, { 0x2a, 0x86, 0x48, 0x86, 0xf7, 0x0d, 0x02, 0x0b }, EVP_sha512 },
};

#define IS_OID(cbs,oid) CBS_mem_equal ((cbs), (oid), sizeof (oid))
#define NUM_ELEMENTS(array) (sizeof (array) / sizeof ((array) [0]))

static const Pkcs12Cipher *
find_cipher (const Pkcs12Cipher *list, size_t count, const CBS *oid)
{
	size_t i;

	for (i = 0; i < count; i++) {
		if (CBS_mem_equal (oid, list [i].oid, list [i].oid_len))
			return &list [i];
	}
	return NULL;
}

static const EVP_MD *
find_digest (const Pkcs12Digest *list, size_t count, const CBS *oid)
{
	size_t i;

	for (i = 0; i < count; i++) {
		if (CBS_mem_equal (oid, list [i].oid, list [i].oid_len))
			return list [i].md ();
	}
	return NULL;
}

// The password as RFC 7292 wants it, appendix B.1.
static int
set_bmp_password (Pkcs12Reader *reader)
{
	const uint8_t *in = (const uint8_t *)reader->password;
	uint8_t *out;

	if (!in)
		return MONO_BTLS_PKCS12_OK;

	// One byte of UTF-8 never needs more than one UTF-16 unit.
	out = reader->bmp_password = OPENSSL_malloc (2 * strlen (reader->password) + 2);
	if (!out)
		return MONO_BTLS_PKCS12_BAD_DATA;

	while (*in) {
		uint32_t c = *in++;
		int more = c < 0x80 ? 0 : (c & 0xe0) == 0xc0 ? 1 : (c & 0xf0) == 0xe0 ? 2 : (c & 0xf8) == 0xf0 ? 3 : -1;

		if (more < 0)
			return MONO_BTLS_PKCS12_BAD_PASSWORD;
		if (more)
			c &= 0x3f >> more;
		while (more--) {
			if ((*in & 0xc0) != 0x80)
				return MONO_BTLS_PKCS12_BAD_PASSWORD;
			c = (c << 6) | (*in++ & 0x3f);
		}

		if (c >= 0x10000) {
			c -= 0x10000;
			*out++ = 0xd8 | ((c >> 18) & 3);
			*out++ = (uint8_t)(c >> 10);
			c = 0xdc00 | (c & 0x3ff);
		}
		*out++ = (uint8_t)(c >> 8);
		*out++ = (uint8_t)c;
	}
	*out++ = 0;
	*out++ = 0;
	reader->bmp_password_len = out - reader->bmp_password;
	return MONO_BTLS_PKCS12_OK;
}

// RFC 7292, appendix B.2.  "id" is 1 for a key, 2 for an IV and 3 for a MAC key.
static int
derive_pkcs12 (const Pkcs12Reader *reader, const CBS *salt, uint8_t id, uint64_t iterations, const EVP_MD *md, uint8_t *out, size_t out_len)
{
	uint8_t d [EVP_MAX_MD_BLOCK_SIZE], b [EVP_MAX_MD_BLOCK_SIZE], a [EVP_MAX_MD_SIZE];
	size_t v = EVP_MD_block_size (md);
	size_t salt_len = CBS_len (salt), password_len = reader->bmp_password_len;
	size_t s_len = (salt_len + v - 1) / v * v;
	size_t i_len = s_len + (password_len + v - 1) / v * v;
	size_t i, j;
	unsigned a_len = 0;
	uint8_t *input;
	EVP_MD_CTX ctx;
	int ret = 0;

	input = OPENSSL_malloc (i_len + 1);
	if (!input)
		return 0;

	EVP_MD_CTX_init (&ctx);
	memset (d, id, v);
	for (i = 0; i < s_len; i++)
		input [i] = CBS_data (salt) [i % salt_len];
	for (; i < i_len; i++)
		input [i] = reader->bmp_password [(i - s_len) % password_len];

	while (out_len > 0) {
		uint64_t round;
		size_t len;

		if (!EVP_DigestInit_ex (&ctx, md, NULL) || !EVP_DigestUpdate (&ctx, d, v) ||
		    !EVP_DigestUpdate (&ctx, input, i_len) || !EVP_DigestFinal_ex (&ctx, a, &a_len))
			goto done;
		for (round = 1; round < iterations; round++) {
			if (!EVP_DigestInit_ex (&ctx, md, NULL) || !EVP_DigestUpdate (&ctx, a, a_len) ||
			    !EVP_DigestFinal_ex (&ctx, a, &a_len))
				goto done;
		}

		len = out_len < a_len ? out_len : a_len;
		memcpy (out, a, len);
		out += len;
		out_len -= len;

		// Each block of the input becomes (block + b + 1) mod 2^(8 * v).
		for (i = 0; i < v; i++)
			b [i] = a [i % a_len];
		for (i = 0; i < i_len; i += v) {
			unsigned carry = 1;
			for (j = v; j-- > 0;) {
				carry += input [i + j] + b [j];
				input [i + j] = (uint8_t)carry;
				carry >>= 8;
			}
		}
	}
	ret = 1;

done:
	EVP_MD_CTX_cleanup (&ctx);
	OPENSSL_cleanse (a, sizeof (a));
	OPENSSL_cleanse (b, sizeof (b));
	OPENSSL_cleanse (input, i_len);
	OPENSSL_free (input);
	return ret;
}

static int
get_iterations (CBS *cbs, uint64_t *iterations)
{
	return CBS_get_asn1_uint64 (cbs, iterations) && *iterations >= 1 && *iterations <= MAX_ITERATIONS;
}

static int
get_pbes1_key (const Pkcs12Reader *reader, const Pkcs12Cipher *cipher, CBS *params, uint8_t *key, uint8_t *iv)
{
	CBS seq, salt;
	uint64_t iterations;

	if (!CBS_get_asn1 (params, &seq, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&seq, &salt, CBS_ASN1_OCTETSTRING) ||
	    !get_iterations (&seq, &iterations))
		return MONO_BTLS_PKCS12_BAD_DATA;

	if (!derive_pkcs12 (reader, &salt, 1, iterations, EVP_sha1 (), key, cipher->key_len) ||
	    !derive_pkcs12 (reader, &salt, 2, iterations, EVP_sha1 (), iv, EVP_CIPHER_iv_length (cipher->cipher ())))
		return MONO_BTLS_PKCS12_BAD_DATA;
	return MONO_BTLS_PKCS12_OK;
}

// RFC 8018, appendix A.4.
static int
get_pbes2_key (const Pkcs12Reader *reader, const Pkcs12Cipher **cipher, CBS *params, uint8_t *key, uint8_t *iv)
{
	CBS seq, kdf, kdf_oid, kdf_params, salt, prf, prf_oid, scheme, scheme_oid, iv_string;
	uint64_t iterations, key_len;
	const EVP_MD *md = EVP_sha1 ();
	size_t iv_len;

	if (!CBS_get_asn1 (params, &seq, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&seq, &kdf, CBS_ASN1_SEQUENCE) ||
	    !CBS_get_asn1 (&kdf, &kdf_oid, CBS_ASN1_OBJECT) || !CBS_get_asn1 (&seq, &scheme, CBS_ASN1_SEQUENCE) ||
	    !CBS_get_asn1 (&scheme, &scheme_oid, CBS_ASN1_OBJECT))
		return MONO_BTLS_PKCS12_BAD_DATA;

	*cipher = find_cipher (pbes2_ciphers, NUM_ELEMENTS (pbes2_ciphers), &scheme_oid);
	if (!*cipher || !IS_OID (&kdf_oid, oid_pbkdf2))
		return MONO_BTLS_PKCS12_NOT_SUPPORTED;

	if (!CBS_get_asn1 (&kdf, &kdf_params, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&kdf_params, &salt, CBS_ASN1_OCTETSTRING) ||
	    !get_iterations (&kdf_params, &iterations))
		return MONO_BTLS_PKCS12_BAD_DATA;
	if (CBS_peek_asn1_tag (&kdf_params, CBS_ASN1_INTEGER) &&
	    (!CBS_get_asn1_uint64 (&kdf_params, &key_len) || key_len != (*cipher)->key_len))
		return MONO_BTLS_PKCS12_BAD_DATA;
	if (CBS_len (&kdf_params) > 0) {
		if (!CBS_get_asn1 (&kdf_params, &prf, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&prf, &prf_oid, CBS_ASN1_OBJECT) ||
		    CBS_len (&kdf_params) != 0)
			return MONO_BTLS_PKCS12_BAD_DATA;
		md = find_digest (hmacs, NUM_ELEMENTS (hmacs), &prf_oid);
		if (!md)
			return MONO_BTLS_PKCS12_NOT_SUPPORTED;
	}

	iv_len = EVP_CIPHER_iv_length ((*cipher)->cipher ());
	if (!CBS_get_asn1 (&scheme, &iv_string, CBS_ASN1_OCTETSTRING) || CBS_len (&iv_string) != iv_len)
		return MONO_BTLS_PKCS12_BAD_DATA;
	memcpy (iv, CBS_data (&iv_string), iv_len);

	if (!PKCS5_PBKDF2_HMAC (reader->password ? reader->password : "", reader->password ? strlen (reader->password) : 0,
				CBS_data (&salt), CBS_len (&salt), (unsigned)iterations, md, (*cipher)->key_len, key))
		return MONO_BTLS_PKCS12_BAD_DATA;
	return MONO_BTLS_PKCS12_OK;
}

// Decrypts "in" with the algorithm that "algorithm", the contents of an AlgorithmIdentifier, describes.
// The caller must free "*out" with free_secret ().
static int
decrypt (const Pkcs12Reader *reader, CBS *algorithm, const CBS *in, uint8_t **out, size_t *out_len)
{
	uint8_t key [EVP_MAX_KEY_LENGTH], iv [EVP_MAX_IV_LENGTH];
	const Pkcs12Cipher *cipher;
	EVP_CIPHER_CTX ctx;
	CBS oid;
	int ret, len, last;

	if (!CBS_get_asn1 (algorithm, &oid, CBS_ASN1_OBJECT))
		return MONO_BTLS_PKCS12_BAD_DATA;

	if (IS_OID (&oid, oid_pbes2)) {
		ret = get_pbes2_key (reader, &cipher, algorithm, key, iv);
	} else {
		cipher = find_cipher (pbes1_ciphers, NUM_ELEMENTS (pbes1_ciphers), &oid);
		ret = cipher ? get_pbes1_key (reader, cipher, algorithm, key, iv) : MONO_BTLS_PKCS12_NOT_SUPPORTED;
	}
	if (ret != MONO_BTLS_PKCS12_OK)
		goto done;

	ret = MONO_BTLS_PKCS12_BAD_DATA;
	if (CBS_len (in) > INT_MAX - EVP_MAX_BLOCK_LENGTH)
		goto done;
	*out = OPENSSL_malloc (CBS_len (in) + EVP_MAX_BLOCK_LENGTH);
	if (!*out)
		goto done;

	EVP_CIPHER_CTX_init (&ctx);
	if (EVP_DecryptInit_ex (&ctx, cipher->cipher (), NULL, NULL, NULL) &&
	    EVP_CIPHER_CTX_set_key_length (&ctx, cipher->key_len) &&
	    EVP_DecryptInit_ex (&ctx, NULL, NULL, key, iv) &&
	    EVP_DecryptUpdate (&ctx, *out, &len, CBS_data (in), (int)CBS_len (in))) {
		// Only a wrong key or damaged data gives a wrong padding.
		if (EVP_DecryptFinal_ex (&ctx, *out + len, &last)) {
			*out_len = (size_t)len + last;
			ret = MONO_BTLS_PKCS12_OK;
		} else {
			ret = MONO_BTLS_PKCS12_BAD_PASSWORD;
		}
	}
	EVP_CIPHER_CTX_cleanup (&ctx);

	if (ret != MONO_BTLS_PKCS12_OK) {
		OPENSSL_cleanse (*out, CBS_len (in) + EVP_MAX_BLOCK_LENGTH);
		OPENSSL_free (*out);
		*out = NULL;
	}

done:
	OPENSSL_cleanse (key, sizeof (key));
	return ret;
}

static void
free_secret (uint8_t *data, size_t len)
{
	if (data) {
		OPENSSL_cleanse (data, len);
		OPENSSL_free (data);
	}
}

// Is this a well-formed key of a kind that EVP_parse_private_key () does not know?
static int
is_unknown_key (CBS key_info)
{
	CBS info, algorithm, oid, key;
	uint64_t version;

	return CBS_get_asn1 (&key_info, &info, CBS_ASN1_SEQUENCE) && CBS_get_asn1_uint64 (&info, &version) && version <= 1 &&
		CBS_get_asn1 (&info, &algorithm, CBS_ASN1_SEQUENCE) && CBS_get_asn1 (&algorithm, &oid, CBS_ASN1_OBJECT) &&
		CBS_get_asn1 (&info, &key, CBS_ASN1_OCTETSTRING) && !IS_OID (&oid, oid_rsa_key) && !IS_OID (&oid, oid_ec_key);
}

static int
read_key (Pkcs12Reader *reader, CBS *key_info)
{
	EVP_PKEY **keys;
	CBS copy = *key_info;
	EVP_PKEY *key = EVP_parse_private_key (key_info);

	if (!key)
		return is_unknown_key (copy) ? MONO_BTLS_PKCS12_NOT_SUPPORTED : MONO_BTLS_PKCS12_BAD_DATA;

	keys = OPENSSL_realloc (reader->keys, (reader->num_keys + 1) * sizeof (EVP_PKEY *));
	if (!keys) {
		EVP_PKEY_free (key);
		return MONO_BTLS_PKCS12_BAD_DATA;
	}
	reader->keys = keys;
	keys [reader->num_keys++] = key;
	return MONO_BTLS_PKCS12_OK;
}

static int
read_shrouded_key (Pkcs12Reader *reader, CBS *value)
{
	CBS info, algorithm, data, key_info;
	uint8_t *plain = NULL;
	size_t plain_len = 0;
	int ret;

	if (!CBS_get_asn1 (value, &info, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&info, &algorithm, CBS_ASN1_SEQUENCE) ||
	    !CBS_get_asn1 (&info, &data, CBS_ASN1_OCTETSTRING))
		return MONO_BTLS_PKCS12_BAD_DATA;

	ret = decrypt (reader, &algorithm, &data, &plain, &plain_len);
	if (ret == MONO_BTLS_PKCS12_OK) {
		CBS_init (&key_info, plain, plain_len);
		ret = read_key (reader, &key_info);
		// A wrong password sometimes gives a valid padding, and only the MAC proves the password.
		if (ret == MONO_BTLS_PKCS12_BAD_DATA && !reader->has_mac)
			ret = MONO_BTLS_PKCS12_BAD_PASSWORD;
	}
	free_secret (plain, plain_len);
	return ret;
}

static int
read_cert (Pkcs12Reader *reader, CBS *value)
{
	CBS bag, type, wrapped, cert;
	const uint8_t *data;
	X509 *x509;

	if (!CBS_get_asn1 (value, &bag, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&bag, &type, CBS_ASN1_OBJECT))
		return MONO_BTLS_PKCS12_BAD_DATA;
	if (!IS_OID (&type, oid_x509_certificate))
		return MONO_BTLS_PKCS12_OK;
	if (!CBS_get_asn1 (&bag, &wrapped, CBS_ASN1_CONTEXT_SPECIFIC | CBS_ASN1_CONSTRUCTED | 0) ||
	    !CBS_get_asn1 (&wrapped, &cert, CBS_ASN1_OCTETSTRING) || CBS_len (&cert) > LONG_MAX)
		return MONO_BTLS_PKCS12_BAD_DATA;

	data = CBS_data (&cert);
	x509 = d2i_X509 (NULL, &data, (long)CBS_len (&cert));
	if (!x509)
		return MONO_BTLS_PKCS12_BAD_DATA;
	if (data != CBS_data (&cert) + CBS_len (&cert) || !sk_X509_push (reader->certs, x509)) {
		X509_free (x509);
		return MONO_BTLS_PKCS12_BAD_DATA;
	}
	return MONO_BTLS_PKCS12_OK;
}

// Reads a SafeContents, which is a sequence of bags.
static int
read_bags (Pkcs12Reader *reader, CBS *contents, int depth)
{
	CBS bags, bag, type, value;
	int ret = MONO_BTLS_PKCS12_OK;

	if (depth > MAX_DEPTH || !CBS_get_asn1 (contents, &bags, CBS_ASN1_SEQUENCE))
		return MONO_BTLS_PKCS12_BAD_DATA;

	while (ret == MONO_BTLS_PKCS12_OK && CBS_len (&bags) > 0) {
		if (!CBS_get_asn1 (&bags, &bag, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&bag, &type, CBS_ASN1_OBJECT) ||
		    !CBS_get_asn1 (&bag, &value, CBS_ASN1_CONTEXT_SPECIFIC | CBS_ASN1_CONSTRUCTED | 0))
			return MONO_BTLS_PKCS12_BAD_DATA;

		if (IS_OID (&type, oid_cert_bag))
			ret = read_cert (reader, &value);
		else if (IS_OID (&type, oid_key_bag))
			ret = read_key (reader, &value);
		else if (IS_OID (&type, oid_shrouded_key_bag))
			ret = read_shrouded_key (reader, &value);
		else if (IS_OID (&type, oid_safe_contents_bag))
			ret = read_bags (reader, &value, depth + 1);
		// The other bags hold neither a certificate nor a key.
	}
	return ret;
}

// The DER form of BER data.  The caller must free "*storage" with free_secret ().
static int
to_der (CBS *cbs, uint8_t **storage, size_t *storage_len)
{
	*storage = NULL;
	*storage_len = 0;
	if (!CBS_asn1_ber_to_der (cbs, storage, storage_len))
		return 0;
	if (*storage)
		CBS_init (cbs, *storage, *storage_len);
	return 1;
}

static int
read_safe_contents (Pkcs12Reader *reader, CBS *contents)
{
	uint8_t *der;
	size_t der_len;
	int ret = MONO_BTLS_PKCS12_BAD_DATA;

	if (to_der (contents, &der, &der_len))
		ret = read_bags (reader, contents, 0);
	free_secret (der, der_len);
	return ret;
}

static int
read_encrypted_contents (Pkcs12Reader *reader, CBS *value)
{
	CBS encrypted_data, info, type, algorithm, data, contents;
	uint8_t *storage = NULL, *plain = NULL;
	size_t plain_len = 0;
	uint64_t version;
	int ret = MONO_BTLS_PKCS12_BAD_DATA;

	if (!CBS_get_asn1 (value, &encrypted_data, CBS_ASN1_SEQUENCE) || !CBS_get_asn1_uint64 (&encrypted_data, &version) ||
	    !CBS_get_asn1 (&encrypted_data, &info, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&info, &type, CBS_ASN1_OBJECT) ||
	    !IS_OID (&type, oid_data) || !CBS_get_asn1 (&info, &algorithm, CBS_ASN1_SEQUENCE) ||
	    !CBS_get_asn1_implicit_string (&info, &data, &storage, CBS_ASN1_CONTEXT_SPECIFIC | 0, CBS_ASN1_OCTETSTRING))
		return ret;

	ret = decrypt (reader, &algorithm, &data, &plain, &plain_len);
	if (ret == MONO_BTLS_PKCS12_OK) {
		CBS_init (&contents, plain, plain_len);
		ret = read_safe_contents (reader, &contents);
		if (ret == MONO_BTLS_PKCS12_BAD_DATA && !reader->has_mac)
			ret = MONO_BTLS_PKCS12_BAD_PASSWORD;
	}
	free_secret (plain, plain_len);
	OPENSSL_free (storage);
	return ret;
}

static int
check_mac (const Pkcs12Reader *reader, CBS *mac_data, const CBS *data)
{
	uint8_t key [EVP_MAX_MD_SIZE], result [EVP_MAX_MD_SIZE];
	CBS mac, algorithm, oid, expected, salt;
	uint64_t iterations = 1;
	unsigned result_len;
	const EVP_MD *md;
	int ret;

	if (!CBS_get_asn1 (mac_data, &mac, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&mac, &algorithm, CBS_ASN1_SEQUENCE) ||
	    !CBS_get_asn1 (&algorithm, &oid, CBS_ASN1_OBJECT) || !CBS_get_asn1 (&mac, &expected, CBS_ASN1_OCTETSTRING) ||
	    !CBS_get_asn1 (mac_data, &salt, CBS_ASN1_OCTETSTRING) ||
	    (CBS_len (mac_data) > 0 && !get_iterations (mac_data, &iterations)))
		return MONO_BTLS_PKCS12_BAD_DATA;

	md = find_digest (digests, NUM_ELEMENTS (digests), &oid);
	if (!md)
		return MONO_BTLS_PKCS12_NOT_SUPPORTED;

	if (!derive_pkcs12 (reader, &salt, 3, iterations, md, key, EVP_MD_size (md)) ||
	    !HMAC (md, key, EVP_MD_size (md), CBS_data (data), CBS_len (data), result, &result_len))
		ret = MONO_BTLS_PKCS12_BAD_DATA;
	else
		ret = CBS_mem_equal (&expected, result, result_len) ? MONO_BTLS_PKCS12_OK : MONO_BTLS_PKCS12_BAD_PASSWORD;
	OPENSSL_cleanse (key, sizeof (key));
	return ret;
}

static int
read_pfx (Pkcs12Reader *reader, const void *data, int len)
{
	CBS in, pfx, auth_safe, type, wrapped, contents, mac_data, safes, safe, value, octets;
	uint8_t *der = NULL, *safes_der = NULL;
	size_t der_len = 0, safes_der_len = 0;
	uint64_t version;
	int ret = MONO_BTLS_PKCS12_BAD_DATA;

	CBS_init (&in, data, len);
	if (!to_der (&in, &der, &der_len) || !CBS_get_asn1 (&in, &pfx, CBS_ASN1_SEQUENCE) ||
	    !CBS_get_asn1_uint64 (&pfx, &version) || version != 3 ||
	    !CBS_get_asn1 (&pfx, &auth_safe, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&auth_safe, &type, CBS_ASN1_OBJECT))
		goto done;
	if (!IS_OID (&type, oid_data)) {
		// Only a public key can check this file.
		ret = MONO_BTLS_PKCS12_NOT_SUPPORTED;
		goto done;
	}
	if (!CBS_get_asn1 (&auth_safe, &wrapped, CBS_ASN1_CONTEXT_SPECIFIC | CBS_ASN1_CONSTRUCTED | 0) ||
	    !CBS_get_asn1 (&wrapped, &contents, CBS_ASN1_OCTETSTRING))
		goto done;

	ret = set_bmp_password (reader);
	if (ret != MONO_BTLS_PKCS12_OK)
		goto done;
	ret = MONO_BTLS_PKCS12_BAD_DATA;

	// Nothing else is read before the MAC, when there is one, is right.
	if (CBS_len (&pfx) > 0) {
		if (!CBS_get_asn1 (&pfx, &mac_data, CBS_ASN1_SEQUENCE))
			goto done;
		ret = check_mac (reader, &mac_data, &contents);
		if (ret != MONO_BTLS_PKCS12_OK)
			goto done;
		reader->has_mac = 1;
		ret = MONO_BTLS_PKCS12_BAD_DATA;
	}

	if (!to_der (&contents, &safes_der, &safes_der_len) || !CBS_get_asn1 (&contents, &safes, CBS_ASN1_SEQUENCE))
		goto done;

	ret = MONO_BTLS_PKCS12_OK;
	while (ret == MONO_BTLS_PKCS12_OK && CBS_len (&safes) > 0) {
		if (!CBS_get_asn1 (&safes, &safe, CBS_ASN1_SEQUENCE) || !CBS_get_asn1 (&safe, &type, CBS_ASN1_OBJECT) ||
		    !CBS_get_asn1 (&safe, &value, CBS_ASN1_CONTEXT_SPECIFIC | CBS_ASN1_CONSTRUCTED | 0))
			ret = MONO_BTLS_PKCS12_BAD_DATA;
		else if (IS_OID (&type, oid_encrypted_data))
			ret = read_encrypted_contents (reader, &value);
		else if (!IS_OID (&type, oid_data))
			ret = MONO_BTLS_PKCS12_NOT_SUPPORTED;
		else if (CBS_get_asn1 (&value, &octets, CBS_ASN1_OCTETSTRING))
			ret = read_safe_contents (reader, &octets);
		else
			ret = MONO_BTLS_PKCS12_BAD_DATA;
	}

done:
	free_secret (safes_der, safes_der_len);
	free_secret (der, der_len);
	return ret;
}

static void
free_keys (EVP_PKEY **keys, size_t num_keys)
{
	size_t i;

	for (i = 0; i < num_keys; i++)
		EVP_PKEY_free (keys [i]);
	OPENSSL_free (keys);
}

static int
btls_pkcs12_import (MonoBtlsPkcs12 *pkcs12, const void *data, int len, const char *password)
{
	Pkcs12Reader reader;
	int ret;

	memset (&reader, 0, sizeof (reader));
	reader.password = password;
	reader.certs = sk_X509_new_null ();
	if (!reader.certs)
		return MONO_BTLS_PKCS12_BAD_DATA;

	ret = read_pfx (&reader, data, len);
	free_secret (reader.bmp_password, password ? 2 * strlen (password) + 2 : 0);

	if (ret != MONO_BTLS_PKCS12_OK) {
		free_keys (reader.keys, reader.num_keys);
		sk_X509_pop_free (reader.certs, X509_free);
		return ret;
	}

	free_keys (pkcs12->keys, pkcs12->num_keys);
	sk_X509_pop_free (pkcs12->certs, X509_free);
	pkcs12->certs = reader.certs;
	pkcs12->keys = reader.keys;
	pkcs12->num_keys = reader.num_keys;
	return MONO_BTLS_PKCS12_OK;
}

int
mono_btls_pkcs12_import (MonoBtlsPkcs12 *pkcs12, const void *data, int len, const void *password)
{
	char *btls_password = allocate_btls_password (password);
	int ret;

	if (password && !btls_password)
		return MONO_BTLS_PKCS12_BAD_PASSWORD;

	ret = btls_pkcs12_import (pkcs12, data, len, btls_password);

	// No password and an empty password are not the same thing in a file, but nobody can tell which
	// one was used, so try both.  A real password never gets a second chance.
	if (ret == MONO_BTLS_PKCS12_BAD_PASSWORD && (!btls_password || !*btls_password))
		ret = btls_pkcs12_import (pkcs12, data, len, btls_password ? NULL : "");

	if (ret != MONO_BTLS_PKCS12_OK)
		ERR_clear_error ();
	deallocate_btls_password (btls_password);
	return ret;
}

// The private key of a certificate, or NULL.
EVP_PKEY *
mono_btls_pkcs12_get_private_key (MonoBtlsPkcs12 *pkcs12, int index)
{
	EVP_PKEY *public_key, *ret = NULL;
	size_t i;

	if (index < 0 || (size_t)index >= sk_X509_num (pkcs12->certs))
		return NULL;
	public_key = X509_get_pubkey (sk_X509_value (pkcs12->certs, index));

	for (i = 0; public_key && !ret && i < pkcs12->num_keys; i++) {
		if (EVP_PKEY_cmp (public_key, pkcs12->keys [i]) == 1)
			ret = EVP_PKEY_up_ref (pkcs12->keys [i]);
	}
	EVP_PKEY_free (public_key);
	ERR_clear_error ();
	return ret;
}
