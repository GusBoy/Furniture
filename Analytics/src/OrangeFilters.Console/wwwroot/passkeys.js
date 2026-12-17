// Passkeys (WebAuthn) for the console, design decision 28. A form with data-passkey="create" or "get" first posts itself to its
// data-options address; a JSON answer goes to the browser's WebAuthn, and the browser's answer is put in the form's CredentialJson
// and the form is sent. Any other answer (a redirect to sign in again) is followed. No inline script: the CSP allows 'self' only.
(() => {
  "use strict";
  const forms = document.querySelectorAll("form[data-passkey]");
  const supported = typeof window.PublicKeyCredential === "function" &&
    typeof PublicKeyCredential.parseCreationOptionsFromJSON === "function" &&
    typeof PublicKeyCredential.parseRequestOptionsFromJSON === "function";
  if (!supported) {
    forms.forEach((form) => { form.hidden = true; });
    document.querySelectorAll("[data-unsupported]").forEach((note) => { note.hidden = false; });
    return;
  }
  forms.forEach((form) => {
    form.addEventListener("submit", async (event) => {
      const field = form.elements.namedItem("CredentialJson");
      if (field.value) return;
      event.preventDefault();
      const button = form.querySelector("button[type='submit']");
      if (button) button.disabled = true;
      try {
        const answer = await fetch(form.dataset.options, { method: "POST", body: new FormData(form), credentials: "same-origin" });
        if (answer.redirected || !(answer.headers.get("Content-Type") || "").startsWith("application/json")) {
          window.location.assign(answer.url);
          return;
        }
        const options = await answer.json();
        const credential = form.dataset.passkey === "create"
          ? await navigator.credentials.create({ publicKey: PublicKeyCredential.parseCreationOptionsFromJSON(options) })
          : await navigator.credentials.get({ publicKey: PublicKeyCredential.parseRequestOptionsFromJSON(options) });
        if (!credential) return;
        field.value = JSON.stringify(credential);
        form.submit();
      } catch (error) {
        // the person closed the browser's window or the key refused: nothing is sent, the form stays as it was
        if (button) button.disabled = false;
      }
    });
  });
})();
