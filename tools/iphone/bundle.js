import {cbc} from "@noble/ciphers/aes";
import {sha512,sha256} from "@noble/hashes/sha2";
import {hmac} from "@noble/hashes/hmac";
import {concatBytes,equalBytes} from "@noble/ciphers/utils";
window.wire={cbc,sha512,sha256,hmac,concatBytes,equalBytes};