function toBase64Url(value) {
    if (value === undefined || value === null) {
        return undefined;
    }

    if (typeof value === "string") {
        return value;
    }

    const bytes = value instanceof Uint8Array
        ? value
        : value instanceof ArrayBuffer
            ? new Uint8Array(value)
            : new Uint8Array(value);

    let binary = "";
    for (const byte of bytes) {
        binary += String.fromCharCode(byte);
    }

    return btoa(binary)
        .replace(/\+/g, "-")
        .replace(/\//g, "_")
        .replace(/=+$/g, "");
}

function serializeCredential(credential) {
    const response = credential.response;
    return JSON.stringify({
        authenticatorAttachment: credential.authenticatorAttachment,
        clientExtensionResults: credential.getClientExtensionResults?.() ?? {},
        id: credential.id,
        rawId: toBase64Url(credential.rawId),
        response: {
            attestationObject: toBase64Url(response.attestationObject),
            authenticatorData: toBase64Url(
                response.authenticatorData ?? response.getAuthenticatorData?.()),
            clientDataJSON: toBase64Url(response.clientDataJSON),
            publicKey: toBase64Url(response.getPublicKey?.()),
            publicKeyAlgorithm: response.getPublicKeyAlgorithm?.(),
            transports: response.getTransports?.(),
            signature: toBase64Url(response.signature),
            userHandle: toBase64Url(response.userHandle)
        },
        type: credential.type
    });
}

async function getCsrfHeaders() {
    const response = await fetch("/auth/csrf", {
        credentials: "same-origin"
    });
    if (!response.ok) {
        throw new Error("Nie można pobrać tokenu zabezpieczającego.");
    }

    const { headerName, token } = await response.json();
    return {
        "Content-Type": "application/json",
        [headerName]: token
    };
}

async function postJson(url, body) {
    const headers = await getCsrfHeaders();
    const response = await fetch(url, {
        method: "POST",
        credentials: "same-origin",
        headers,
        body: JSON.stringify(body)
    });

    if (!response.ok) {
        if (response.status === 409) {
            throw new Error("Uwierzytelnienie jest tymczasowo zablokowane.");
        }
        throw new Error("Operacja uwierzytelniania nie powiodła się.");
    }
}

export async function isOwnerConfigured() {
    const response = await fetch("/auth/owner", {
        credentials: "same-origin"
    });
    if (!response.ok) {
        throw new Error("Nie można sprawdzić konfiguracji właściciela.");
    }
    const result = await response.json();
    return result.configured;
}

export async function registerOwner(bootstrapCode) {
    const response = await fetch("/auth/bootstrap/options", {
        method: "POST",
        credentials: "same-origin",
        headers: await getCsrfHeaders(),
        body: JSON.stringify({ code: bootstrapCode })
    });
    if (!response.ok) {
        throw new Error("Kod uruchomieniowy jest nieprawidłowy.");
    }

    const options = await response.json();
    const credential = await navigator.credentials.create({
        publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options)
    });
    if (!credential) {
        throw new Error("Nie utworzono klucza passkey.");
    }

    await postJson("/auth/bootstrap/register", {
        credentialJson: serializeCredential(credential)
    });
}

export async function loginOwner() {
    const headers = await getCsrfHeaders();
    const response = await fetch("/auth/passkey/options", {
        method: "POST",
        credentials: "same-origin",
        headers
    });
    if (!response.ok) {
        throw new Error("Nie można rozpocząć logowania.");
    }

    const options = await response.json();
    const credential = await navigator.credentials.get({
        publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options)
    });
    if (!credential) {
        throw new Error("Nie wybrano klucza passkey.");
    }

    await postJson("/auth/passkey/login", {
        credentialJson: serializeCredential(credential)
    });
}
