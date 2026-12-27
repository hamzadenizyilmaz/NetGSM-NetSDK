window.NetGsmApi = (() => {
  const TOKEN_KEY = "netgsm_panel_token";

  function getToken() {
    return sessionStorage.getItem(TOKEN_KEY) || "";
  }

  function setToken(token) {
    if (token) {
      sessionStorage.setItem(TOKEN_KEY, token);
    } else {
      sessionStorage.removeItem(TOKEN_KEY);
    }
  }

  function esc(value) {
    if (value === null || value === undefined) return "";
    return String(value)
      .replaceAll("&", "&amp;")
      .replaceAll("<", "&lt;")
      .replaceAll(">", "&gt;")
      .replaceAll('"', "&quot;")
      .replaceAll("'", "&#39;");
  }

  function newIdempotencyKey() {
    if (window.crypto && typeof window.crypto.randomUUID === "function") {
      return window.crypto.randomUUID();
    }
    return "idemp-" + Date.now() + "-" + Math.random().toString(16).slice(2);
  }

  async function request(method, path, body = null, extraHeaders = {}) {
    const headers = {
      "X-Requested-With": "NetGSM-Panel",
      ...extraHeaders
    };
    const token = getToken();
    if (token) {
      headers["Authorization"] = `Bearer ${token}`;
    }

    const opts = { method, headers };
    if (body instanceof FormData) {
      opts.body = body;
    } else if (body !== null) {
      headers["Content-Type"] = "application/json";
      opts.body = JSON.stringify(body);
    }

    const res = await fetch(path, opts);
    const contentType = res.headers.get("content-type") || "";
    const isJson = contentType.includes("application/json");
    const data = isJson ? await res.json().catch(() => null) : await res.text();

    if (!res.ok) {
      if (res.status === 401 && path !== "/api/auth/login") {
        setToken("");
        window.dispatchEvent(new CustomEvent("netgsm:unauthorized"));
      }
      const errObj = data && data.error ? data.error : null;
      const err = new Error(errObj ? `[${errObj.code}] ${errObj.message}` : `HTTP ${res.status}`);
      err.status = res.status;
      err.code = errObj ? errObj.code : "NGSDK-UI-0001";
      err.correlationId = errObj ? errObj.correlationId : "";
      err.detail = errObj;
      throw err;
    }

    return data;
  }

  async function downloadCsv(path, fileName) {
    const headers = { "X-Requested-With": "NetGSM-Panel" };
    const token = getToken();
    if (token) headers["Authorization"] = `Bearer ${token}`;
    const res = await fetch(path, { headers });
    if (!res.ok) {
      throw new Error(`Dışa aktarma başarısız (HTTP ${res.status})`);
    }
    const blob = await res.blob();
    const url = URL.createObjectURL(blob);
    const a = document.createElement("a");
    a.href = url;
    a.download = fileName;
    document.body.appendChild(a);
    a.click();
    a.remove();
    URL.revokeObjectURL(url);
  }

  return { getToken, setToken, esc, newIdempotencyKey, request, downloadCsv };
})();
