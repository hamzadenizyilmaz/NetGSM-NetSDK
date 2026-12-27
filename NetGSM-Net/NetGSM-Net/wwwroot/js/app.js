(() => {
  const { esc, request, newIdempotencyKey, downloadCsv, getToken, setToken } = window.NetGsmApi;

  const state = {
    user: null,
    accounts: [],
    selectedAccountId: "",
    currentPage: "dashboard",
    emergencyStop: false
  };

  const pageTitles = {
    dashboard: "Dashboard",
    accounts: "Hesaplar & Entegrasyon Yönetimi",
    sms: "SMS Merkezi",
    otp: "OTP Merkezi",
    whatsapp: "WhatsApp Business Merkezi",
    iys: "İYS (İleti Yönetim Sistemi) Merkezi",
    voice: "Sesli Mesaj Merkezi",
    fax: "Faks Merkezi",
    telephony: "Sabit Telefon & Netsantral Merkezi",
    reports: "Raporlar & Dışa Aktarma",
    webhooks: "Webhook Yönetimi & DLQ",
    errors: "Hata Kodu Merkezi",
    admin: "Sistem Yönetimi & Güvenlik"
  };

  function formatTrDate(value) {
    if (!value) return "-";
    const d = new Date(value);
    if (Number.isNaN(d.getTime())) return String(value);
    return d.toLocaleString("tr-TR", {
      timeZone: "Europe/Istanbul",
      year: "numeric",
      month: "2-digit",
      day: "2-digit",
      hour: "2-digit",
      minute: "2-digit",
      second: "2-digit"
    });
  }

  function toast(message, kind = "info", title = "") {
    const meta = {
      ok: { icon: "fa-circle-check", title: "Onay" },
      warn: { icon: "fa-triangle-exclamation", title: "Uyarı" },
      error: { icon: "fa-circle-xmark", title: "Hata" },
      info: { icon: "fa-circle-info", title: "Bilgi" }
    }[kind] || { icon: "fa-circle-info", title: "Bilgi" };

    const region = document.getElementById("toast-region");
    const dedupKey = `${kind}|${title || meta.title}|${message}`;
    if (Array.from(region.children).some((child) => child.dataset.dedupKey === dedupKey && !child.dataset.closing)) {
      return;
    }
    const el = document.createElement("div");
    el.dataset.dedupKey = dedupKey;
    el.className = `toast toast-${kind}`;
    el.setAttribute("role", kind === "error" ? "alert" : "status");
    el.innerHTML = `
      <span class="toast-icon" aria-hidden="true"><i class="fa-solid fa-fw ${meta.icon}"></i></span>
      <div class="toast-body">
        <strong class="toast-title">${esc(title || meta.title)}</strong>
        <span class="toast-msg">${esc(message)}</span>
      </div>
      <button type="button" class="toast-close" aria-label="Bildirimi kapat"><i class="fa-solid fa-xmark" aria-hidden="true"></i></button>
      <div class="toast-progress" aria-hidden="true"></div>`;

    const dismiss = () => {
      if (el.dataset.closing) return;
      el.dataset.closing = "1";
      el.classList.add("toast-leaving");
      setTimeout(() => el.remove(), 220);
    };
    el.querySelector(".toast-close").onclick = dismiss;
    region.appendChild(el);
    setTimeout(dismiss, 4800);
  }

  function isValidTrGsm(phone) {
    return /^\+905\d{9}$/.test(String(phone || "").trim());
  }

  function isValidE164(phone) {
    return /^\+[1-9]\d{7,14}$/.test(String(phone || "").trim());
  }

  function isValidEmail(val) {
    return /^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(String(val || "").trim());
  }

  function warnField(el, message, title = "Format Uyarısı") {
    toast(message, "warn", title);
    if (el && typeof el.focus === "function") el.focus();
  }

  function confirmDialog(title, message) {
    return new Promise((resolve) => {
      const modal = document.getElementById("confirm-modal");
      document.getElementById("confirm-title").textContent = title;
      document.getElementById("confirm-message").textContent = message;
      modal.classList.remove("hidden");
      const okBtn = document.getElementById("confirm-ok");
      const cancelBtn = document.getElementById("confirm-cancel");
      const onKey = (ev) => { if (ev.key === "Escape") cleanup(false); };
      const onBackdrop = (ev) => { if (ev.target === modal) cleanup(false); };
      const cleanup = (val) => {
        modal.classList.add("hidden");
        okBtn.onclick = null;
        cancelBtn.onclick = null;
        modal.removeEventListener("click", onBackdrop);
        document.removeEventListener("keydown", onKey);
        resolve(val);
      };
      okBtn.onclick = () => cleanup(true);
      cancelBtn.onclick = () => cleanup(false);
      modal.addEventListener("click", onBackdrop);
      document.addEventListener("keydown", onKey);
    });
  }

  function getSelectedAccount() {
    return state.accounts.find((a) => a.id === state.selectedAccountId) || null;
  }

  function hasPermission(perm) {
    return state.user && Array.isArray(state.user.permissions) && state.user.permissions.includes(perm);
  }

  function statusBadge(status) {
    if (status === "Failed" || status === "Rejected" || status === "DeadLettered" || status === "Unhealthy") {
      return `<span class="badge badge-danger"><i class="fa-solid fa-fw fa-circle-xmark" aria-hidden="true"></i> ${esc(status)}</span>`;
    }
    if (status === "UnknownOutcome" || status === "Pending" || status === "Unknown") {
      return `<span class="badge badge-warn"><i class="fa-solid fa-fw fa-clock" aria-hidden="true"></i> ${esc(status)}</span>`;
    }
    return `<span class="badge badge-ok"><i class="fa-solid fa-fw fa-circle-check" aria-hidden="true"></i> ${esc(status)}</span>`;
  }

  function severityBadge(sev) {
    const map = [
      { label: "INFO", cls: "badge-info", icon: "fa-circle-info" },
      { label: "WARNING", cls: "badge-warn", icon: "fa-triangle-exclamation" },
      { label: "ERROR", cls: "badge-danger", icon: "fa-circle-xmark" },
      { label: "CRITICAL", cls: "badge-danger", icon: "fa-circle-exclamation" }
    ];
    const info = map[sev] || { label: String(sev), cls: "badge-info", icon: "fa-circle-info" };
    return `<span class="badge ${info.cls}"><i class="fa-solid fa-fw ${info.icon}" aria-hidden="true"></i> ${esc(info.label)}</span>`;
  }

  function renderNoAccountState(main, serviceName) {
    main.innerHTML = `
      <div class="alert alert-warn">
        <div class="alert-body">
          <i class="fa-solid fa-fw fa-triangle-exclamation" aria-hidden="true"></i>
          <span>${esc(serviceName)} işlemleri için önce <strong>Hesaplar &amp; Entegrasyon</strong> ekranından bir NetGSM hesabı tanımlayın.</span>
        </div>
        <button id="go-accounts-btn" class="btn btn-primary btn-sm" type="button">
          <i class="fa-solid fa-fw fa-plug" aria-hidden="true"></i>
          <span>Hesap Tanımla</span>
        </button>
      </div>`;
    document.getElementById("go-accounts-btn").onclick = () => navigate("accounts");
  }

  function renderAccountPicker() {
    const sel = document.getElementById("global-account-select");
    if (!state.accounts.length) {
      sel.innerHTML = `<option value="">Tanımlı NetGSM hesabı yok</option>`;
      state.selectedAccountId = "";
    } else {
      if (!state.accounts.some((a) => a.id === state.selectedAccountId)) {
        state.selectedAccountId = state.accounts[0].id;
      }
      sel.innerHTML = state.accounts
        .map((a) => `<option value="${esc(a.id)}" ${a.id === state.selectedAccountId ? "selected" : ""}>${esc(a.name)} (${esc(a.environment)})</option>`)
        .join("");
    }
    const acc = getSelectedAccount();
    const envPill = document.getElementById("env-pill");
    if (acc && acc.environment === "Production") {
      envPill.innerHTML = `<i class="fa-solid fa-fw fa-bolt" aria-hidden="true"></i> PRODUCTION`;
      envPill.className = "badge badge-prod";
    } else {
      envPill.innerHTML = `<i class="fa-solid fa-fw fa-flask" aria-hidden="true"></i> ${acc ? "SANDBOX" : "HESAP YOK"}`;
      envPill.className = "badge badge-sandbox";
    }
  }

  async function refreshAccounts() {
    const res = await request("GET", "/api/accounts");
    state.accounts = res.accounts || [];
    renderAccountPicker();
  }

  function setEmergencyBadge(active) {
    state.emergencyStop = !!active;
    document.getElementById("killswitch-pill").classList.toggle("hidden", !state.emergencyStop);
  }

  function setSidebarOpen(open) {
    document.getElementById("sidebar").classList.toggle("open", open);
    document.getElementById("sidebar-backdrop").classList.toggle("hidden", !open);
  }

  function showLogin() {
    document.getElementById("login-view").classList.remove("hidden");
    document.getElementById("app-shell").classList.add("hidden");
  }

  async function enterPanel() {
    const me = await request("GET", "/api/auth/me");
    state.user = me.user;
    document.getElementById("user-badge").innerHTML = `<i class="fa-solid fa-fw fa-circle-user" aria-hidden="true"></i> ${esc(state.user.username)} (${esc(state.user.role)})`;
    document.getElementById("login-view").classList.add("hidden");
    document.getElementById("app-shell").classList.remove("hidden");
    await refreshAccounts();
    await navigate(state.currentPage || "dashboard");
  }

  async function navigate(page) {
    state.currentPage = page;
    document.querySelectorAll(".nav-item").forEach((b) => b.classList.toggle("active", b.dataset.page === page));
    setSidebarOpen(false);
    document.getElementById("page-title").textContent = pageTitles[page] || page;
    document.getElementById("breadcrumb-text").textContent = pageTitles[page] || page;

    const main = document.getElementById("main-content");
    main.innerHTML = `<div class="card"><div class="empty-state"><i class="fa-solid fa-fw fa-spinner fa-spin" aria-hidden="true"></i>Veriler yükleniyor...</div></div>`;

    try {
      const renderers = {
        dashboard: renderDashboard,
        accounts: renderAccounts,
        sms: renderSms,
        otp: renderOtp,
        whatsapp: renderWhatsApp,
        iys: renderIys,
        voice: renderVoice,
        fax: renderFax,
        telephony: renderTelephony,
        reports: renderReports,
        webhooks: renderWebhooks,
        errors: renderErrors,
        admin: renderAdmin
      };
      await (renderers[page] || renderDashboard)(main);
    } catch (err) {
      main.innerHTML = `<div class="alert alert-error" role="alert"><div class="alert-body"><i class="fa-solid fa-fw fa-circle-exclamation" aria-hidden="true"></i><span>${esc(err.message)}</span></div></div>`;
    }
  }

  async function renderDashboard(main) {
    const res = await request("GET", "/api/dashboard/summary");
    const d = res.dashboard;
    setEmergencyBadge(d.emergencySendingStop);

    const bars = (d.dailySeries || []).slice(-14).map((pt) => {
      const max = Math.max(1, ...d.dailySeries.map((x) => x.total));
      const h = Math.max(8, Math.round((pt.total / max) * 86));
      return `<div class="chart-col">
        <span class="chart-val">${esc(pt.total)}</span>
        <div class="chart-bar" style="height:${h}px;" title="${esc(pt.date)}: ${esc(pt.total)}"></div>
        <span class="chart-lbl">${esc(pt.date.slice(8))}</span>
      </div>`;
    }).join("");

    const recentRows = (d.recentOperations || []).map((o) => `
      <tr>
        <td class="mono nowrap">${esc(formatTrDate(o.createdAt))}</td>
        <td><strong>${esc(o.service)}</strong> <span class="muted">/ ${esc(o.action)}</span></td>
        <td><span class="badge ${o.environment === "Production" ? "badge-prod" : "badge-sandbox"}">${esc(o.environment)}</span></td>
        <td>${statusBadge(o.status)}</td>
        <td class="mono">${esc(o.maskedTarget)}</td>
        <td><code>${esc(o.providerJobId || "-")}</code></td>
        <td class="mono">${esc(o.errorCode || "-")}</td>
      </tr>`).join("");

    main.innerHTML = `
      ${d.emergencySendingStop ? `<div class="alert alert-error" role="alert"><div class="alert-body"><i class="fa-solid fa-fw fa-ban" aria-hidden="true"></i><div><strong>ACİL DURDURMA AKTİF:</strong> Tüm giden ücretli iletişim işlemleri yönetici tarafından durduruldu.</div></div></div>` : ""}

      <div class="grid grid-4">
        <div class="card">
          <div class="kpi-head"><span class="kpi-label">Toplam İşlem (30 Gün)</span><span class="kpi-icon"><i class="fa-solid fa-fw fa-paper-plane" aria-hidden="true"></i></span></div>
          <div class="kpi-value">${esc(d.operations.total)}</div>
          <div class="kpi-sub">Bugün: ${esc(d.operations.todayCount)}, Bu Ay: ${esc(d.operations.monthlyCount)}</div>
        </div>
        <div class="card">
          <div class="kpi-head"><span class="kpi-label">Kabul / Teslim Oranı</span><span class="kpi-icon"><i class="fa-solid fa-fw fa-circle-check" aria-hidden="true"></i></span></div>
          <div class="kpi-value">%${esc(d.operations.successRatePercent)}</div>
          <div class="kpi-sub">Hata: %${esc(d.operations.errorRatePercent)}, Belirsiz: ${esc(d.operations.unknownOutcome)}</div>
        </div>
        <div class="card">
          <div class="kpi-head"><span class="kpi-label">NetGSM Hesapları</span><span class="kpi-icon"><i class="fa-solid fa-fw fa-plug" aria-hidden="true"></i></span></div>
          <div class="kpi-value">${esc(d.accounts.active)} / ${esc(d.accounts.total)}</div>
          <div class="kpi-sub">Sandbox: ${esc(d.accounts.sandbox)}, Canlı: ${esc(d.accounts.production)}, Sağlıklı: ${esc(d.accounts.healthy)}</div>
        </div>
        <div class="card">
          <div class="kpi-head"><span class="kpi-label">Webhook Sağlığı</span><span class="kpi-icon"><i class="fa-solid fa-fw fa-link" aria-hidden="true"></i></span></div>
          <div class="kpi-value">${esc(d.webhooks.processed)} / ${esc(d.webhooks.total)}</div>
          <div class="kpi-sub">Dead-Letter (DLQ): ${esc(d.webhooks.deadLettered)}</div>
        </div>
      </div>

      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-chart-column" aria-hidden="true"></i> Günlük İşlem Hacmi</h3></div>
          ${bars ? `<div class="chart-wrap">${bars}</div>` : `<div class="empty-state"><i class="fa-solid fa-fw fa-chart-column" aria-hidden="true"></i>Henüz işlem kaydı yok. Gerçek işlem gerçekleştikçe grafik otomatik güncellenir.</div>`}
        </div>
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-layer-group" aria-hidden="true"></i> Hizmet Dağılımı</h3></div>
          <div class="table-wrap"><table>
            <thead><tr><th>Hizmet</th><th>Toplam</th><th>Başarısız</th><th>Segment</th></tr></thead>
            <tbody>
              ${(d.byService || []).length ? d.byService.map((s) => `<tr><td><strong>${esc(s.service)}</strong></td><td>${esc(s.total)}</td><td>${esc(s.failed)}</td><td>${esc(s.segments)}</td></tr>`).join("") : `<tr><td colspan="4" class="empty-state"><i class="fa-solid fa-fw fa-folder-open" aria-hidden="true"></i>Kayıt yok</td></tr>`}
            </tbody>
          </table></div>
        </div>
      </div>

      <div class="card">
        <div class="card-header">
          <h3><i class="fa-solid fa-fw fa-clock-rotate-left" aria-hidden="true"></i> Son İşlemler</h3>
          <button id="dash-refresh-btn" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-rotate" aria-hidden="true"></i><span>Yenile</span></button>
        </div>
        <div class="table-wrap"><table>
          <thead><tr><th>Tarih (+03:00)</th><th>Hizmet</th><th>Ortam</th><th>Durum</th><th>Hedef (Maskeli)</th><th>Job ID</th><th>Hata Kodu</th></tr></thead>
          <tbody>${recentRows || `<tr><td colspan="7" class="empty-state"><i class="fa-solid fa-fw fa-inbox" aria-hidden="true"></i>Henüz işlem yapılmadı.</td></tr>`}</tbody>
        </table></div>
      </div>`;

    document.getElementById("dash-refresh-btn").onclick = () => navigate("dashboard");
  }

  async function renderAccounts(main) {
    await refreshAccounts();
    const rows = state.accounts.map((a) => `
      <tr>
        <td><strong>${esc(a.name)}</strong><br><small class="muted">Başlık: <span class="mono">${esc(a.defaultSender || "-")}</span></small></td>
        <td><span class="badge ${a.environment === "Production" ? "badge-prod" : "badge-sandbox"}">${esc(a.environment)}</span></td>
        <td>${statusBadge(a.lastHealthStatus)}</td>
        <td class="mono">${a.lastKnownCreditBalance !== null && a.lastKnownCreditBalance !== undefined ? esc(a.lastKnownCreditBalance) : "-"}</td>
        <td class="nowrap">${esc(a.dailySmsLimit)} / gün</td>
        <td>
          <button class="btn btn-outline btn-sm acc-test-btn" data-id="${esc(a.id)}" type="button">
            <i class="fa-solid fa-fw fa-plug-circle-check" aria-hidden="true"></i>
            <span>Bağlantı Testi</span>
          </button>
        </td>
      </tr>`).join("");

    main.innerHTML = `
      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-plug" aria-hidden="true"></i> Kayıtlı NetGSM Hesapları</h3></div>
        <div class="table-wrap"><table>
          <thead><tr><th>Hesap</th><th>Ortam</th><th>Sağlık</th><th>Bilinen Kredi</th><th>Günlük Limit</th><th>İşlemler</th></tr></thead>
          <tbody>${rows || `<tr><td colspan="6" class="empty-state"><i class="fa-solid fa-fw fa-plug-circle-plus" aria-hidden="true"></i>Henüz NetGSM hesabı tanımlanmadı. Aşağıdan yeni hesap ekleyin.</td></tr>`}</tbody>
        </table></div>
        <div id="acc-test-output" class="code-box hidden mt-12"></div>
      </div>

      ${hasPermission("accounts.manage") ? `
      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-circle-plus" aria-hidden="true"></i> Yeni NetGSM Hesabı Ekle</h3></div>
        <form id="account-create-form" class="card-form">
          <div class="form-row">
            <div class="field"><label for="acc-name">Hesap Adı</label><input id="acc-name" required maxlength="120" placeholder="Örn: Test Hesabı"></div>
            <div class="field"><label for="acc-env">Ortam</label>
              <select id="acc-env"><option value="0">Sandbox (Ücretsiz Test)</option><option value="1">Production (Canlı)</option></select>
            </div>
            <div class="field"><label for="acc-sender">Varsayılan Başlık</label><input id="acc-sender" maxlength="35" placeholder="TESTHEADER"></div>
          </div>
          <div class="form-row">
            <div class="field"><label for="acc-apikey">API Anahtarı (Refresh Token)</label><input id="acc-apikey" type="password" placeholder="Canlı ortam için zorunlu, Sandbox için opsiyonel"></div>
            <div class="field"><label for="acc-user">Abone / Kullanıcı Adı</label><input id="acc-user" placeholder="8500000000"></div>
            <div class="field"><label for="acc-pass">Alt Kullanıcı Şifresi</label><input id="acc-pass" type="password" placeholder="••••••••"></div>
          </div>
          <div class="field"><label for="acc-services">Aktif Hizmetler (virgülle)</label><input id="acc-services" value="sms,otp,balance,webhooks,whatsapp,iys,voice,fax,landline,netsantral"></div>
          <div class="form-row">
            <div class="field"><label for="acc-daily">Günlük Limit</label><input id="acc-daily" type="number" min="1" value="1000"></div>
            <div class="field"><label for="acc-monthly">Aylık Limit</label><input id="acc-monthly" type="number" min="1" value="25000"></div>
            <div class="field"><label for="acc-batch">Toplu Alıcı Sınırı</label><input id="acc-batch" type="number" min="1" value="500"></div>
          </div>
          <div id="acc-prod-wrap" class="checkbox-row hidden">
            <input id="acc-allow-prod" type="checkbox"><label for="acc-allow-prod">Canlı (Production) ücretli işlemlere açık onay ver</label>
          </div>
          <div class="form-actions">
            <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-floppy-disk" aria-hidden="true"></i><span>Hesabı Güvenli Kaydet</span></button>
          </div>
        </form>
      </div>` : ""}`;

    main.querySelectorAll(".acc-test-btn").forEach((btn) => {
      btn.onclick = async () => {
        btn.disabled = true;
        const out = document.getElementById("acc-test-output");
        try {
          const res = await request("POST", `/api/accounts/${btn.dataset.id}/test-connection`, {});
          out.classList.remove("hidden");
          out.textContent = JSON.stringify(res, null, 2);
          toast("Bağlantı testi başarılı!", "ok");
          await refreshAccounts();
        } catch (err) {
          out.classList.remove("hidden");
          out.textContent = err.message;
          toast(err.message, "error");
        } finally {
          btn.disabled = false;
        }
      };
    });

    const form = document.getElementById("account-create-form");
    if (form) {
      const envSel = document.getElementById("acc-env");
      const prodWrap = document.getElementById("acc-prod-wrap");
      const prodChk = document.getElementById("acc-allow-prod");
      envSel.onchange = () => {
        const isProd = envSel.value === "1";
        prodWrap.classList.toggle("hidden", !isProd);
        if (!isProd) prodChk.checked = false;
      };

      form.onsubmit = async (e) => {
        e.preventDefault();
        try {
          await request("POST", "/api/accounts", {
            name: document.getElementById("acc-name").value,
            environment: Number(envSel.value),
            allowProductionOperations: prodChk.checked,
            apiKey: document.getElementById("acc-apikey").value || null,
            username: document.getElementById("acc-user").value || null,
            password: document.getElementById("acc-pass").value || null,
            defaultSender: document.getElementById("acc-sender").value || null,
            enabledServicesCsv: document.getElementById("acc-services").value,
            isActive: true,
            dailySmsLimit: Number(document.getElementById("acc-daily").value),
            monthlySmsLimit: Number(document.getElementById("acc-monthly").value),
            maxRecipientsPerBatch: Number(document.getElementById("acc-batch").value)
          });
          toast("NetGSM hesabı şifrelenerek kaydedildi.", "ok");
          await navigate("accounts");
        } catch (err) {
          toast(err.message, "error");
        }
      };
    }
  }

  async function renderSms(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "SMS"); return; }

    main.innerHTML = `
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header">
            <h3><i class="fa-solid fa-fw fa-comment-sms" aria-hidden="true"></i> Tekil / Toplu SMS Gönderimi</h3>
            <span class="badge ${acc.environment === "Production" ? "badge-prod" : "badge-sandbox"}">${esc(acc.environment)}</span>
          </div>
          <form id="sms-send-form" class="card-form" novalidate>
            <div class="form-row">
              <div class="field"><label for="sms-sender">Gönderici Başlığı</label><input id="sms-sender" value="${esc(acc.defaultSender || "TESTHEADER")}" maxlength="35" required></div>
              <div class="field"><label for="sms-encoding">Kodlama</label>
                <select id="sms-encoding"><option value="DEFAULT">DEFAULT (GSM-7)</option><option value="TURKISH">TURKISH (TR Shift)</option><option value="UNICODE">UNICODE (UCS-2)</option></select>
              </div>
            </div>
            <div class="field"><label for="sms-recipients">Alıcı Numaralar</label>
              <textarea id="sms-recipients" required placeholder="+905000000001 (her satıra bir numara)"></textarea>
            </div>
            <div class="field"><label for="sms-text">Mesaj İçeriği</label>
              <textarea id="sms-text" required placeholder="Mesaj metninizi yazın..."></textarea>
              <div class="length-meter">
                <i class="fa-solid fa-fw fa-ruler-horizontal" aria-hidden="true"></i>
                <span id="sms-length-info">Etkin Uzunluk: 0/160 | Segment: 0 | Kalan: 160 | Önerilen: DEFAULT</span>
              </div>
            </div>
            <div class="form-row">
              <div class="field"><label for="sms-iys">İYS Filtresi (Opsiyonel)</label>
                <select id="sms-iys"><option value="">Seçilmedi</option><option value="0">0 - Bilgilendirme (Ticari Değil)</option><option value="11">11 - Bireysel Ticari (İYS)</option><option value="12">12 - Tacir Ticari (İYS)</option></select>
              </div>
              <div class="field"><label for="sms-ref">Referans ID (Opsiyonel)</label><input id="sms-ref" maxlength="64" placeholder="siparis-12345"></div>
            </div>
            <div class="form-actions">
              <button id="sms-send-btn" type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-paper-plane" aria-hidden="true"></i><span>SMS Gönder</span></button>
            </div>
          </form>
          <div id="sms-send-result" class="code-box hidden mt-12"></div>
        </div>

        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-magnifying-glass" aria-hidden="true"></i> Hızlı Sorgular (Rapor, Gelen Kutusu, İptal)</h3></div>
          <div class="field"><label for="sms-job-id">Job ID</label><input id="sms-job-id" class="mono" placeholder="NetGSM jobId"></div>
          <div class="action-bar mb-14">
            <button id="btn-sms-report" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-file-lines" aria-hidden="true"></i><span>Teslimat Raporu</span></button>
            <button id="btn-sms-stats" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-chart-pie" aria-hidden="true"></i><span>İstatistik</span></button>
            <button id="btn-sms-cancel" class="btn btn-danger btn-sm" type="button"><i class="fa-solid fa-fw fa-ban" aria-hidden="true"></i><span>Görevi İptal Et</span></button>
            <button id="btn-sms-inbox" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-inbox" aria-hidden="true"></i><span>Gelen SMS</span></button>
            <button id="btn-sms-senders" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-id-badge" aria-hidden="true"></i><span>Başlıklar</span></button>
          </div>
          <div id="sms-query-result" class="code-box">Sonuçlar burada görüntülenecek...</div>
        </div>
      </div>

      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-user-slash" aria-hidden="true"></i> Yerel Kara Liste (Hesap Bazlı Gönderim Engeli)</h3></div>
        <form id="blacklist-add-form" class="form-row-inline" novalidate>
          <div class="field"><label for="bl-phone">GSM Numarası</label><input id="bl-phone" placeholder="+905000000099" required></div>
          <div class="field"><label for="bl-reason">Gerekçe</label><input id="bl-reason" placeholder="Alıcı talebi"></div>
          <div class="field"><button type="submit" class="btn btn-outline"><i class="fa-solid fa-fw fa-plus" aria-hidden="true"></i><span>Kara Listeye Ekle</span></button></div>
        </form>
        <div id="blacklist-table-wrap" class="table-wrap"></div>
      </div>`;

    let calcTimer = null;
    const calcLength = () => {
      clearTimeout(calcTimer);
      calcTimer = setTimeout(async () => {
        try {
          const text = document.getElementById("sms-text").value;
          const encoding = document.getElementById("sms-encoding").value;
          const sender = document.getElementById("sms-sender").value;
          const res = await request("POST", "/api/sms/length", { text, encoding, alphanumericSender: !/^\d+$/.test(sender) });
          const c = res.calculation;
          document.getElementById("sms-length-info").textContent =
            `Etkin Uzunluk: ${c.effectiveLength}/${c.maxLimit} | Segment: ${c.parts} | Kalan: ${c.remainingUntilNextPart} | Önerilen: ${res.recommendedEncoding}`;
        } catch (err) {
          document.getElementById("sms-length-info").textContent = err.message;
        }
      }, 150);
    };
    document.getElementById("sms-text").addEventListener("input", calcLength);
    document.getElementById("sms-encoding").addEventListener("change", calcLength);

    document.getElementById("sms-send-form").onsubmit = async (e) => {
      e.preventDefault();
      const btn = document.getElementById("sms-send-btn");
      const senderEl = document.getElementById("sms-sender");
      const recEl = document.getElementById("sms-recipients");
      const textEl = document.getElementById("sms-text");
      const lines = recEl.value.split(/\r?\n|,/).map((x) => x.trim()).filter(Boolean);
      const text = textEl.value.trim();
      if (!senderEl.value.trim()) { warnField(senderEl, "Gönderici başlığı boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      if (!lines.length) { warnField(recEl, "En az bir alıcı numara girin (ör. +905000000001).", "Numara Uyarısı"); return; }
      const invalidPhone = lines.find((n) => !isValidE164(n));
      if (invalidPhone) { warnField(recEl, `Geçersiz numara formatı (${invalidPhone}). Numaralar E.164 (+905XXXXXXXXX) formatında olmalıdır.`, "Numara Formatı Uyarısı"); return; }
      if (!text) { warnField(textEl, "Mesaj içeriği boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      if (acc.environment === "Production") {
        const ok = await confirmDialog("Canlı Ortam Onayı", `PRODUCTION ortamında ${lines.length} alıcıya ücretli SMS gönderilecek. Onaylıyor musunuz?`);
        if (!ok) return;
      }
      btn.disabled = true;
      const out = document.getElementById("sms-send-result");
      try {
        const res = await request("POST", "/api/sms/send", {
          accountId: acc.id,
          sender: document.getElementById("sms-sender").value,
          encoding: document.getElementById("sms-encoding").value,
          iysFilter: document.getElementById("sms-iys").value || null,
          referenceId: document.getElementById("sms-ref").value || null,
          idempotencyKey: newIdempotencyKey(),
          confirmBulk: lines.length > 50,
          messages: lines.map((recipient) => ({ recipient, text }))
        });
        out.classList.remove("hidden");
        out.textContent = JSON.stringify(res, null, 2);
        if (res.response && res.response.jobId) {
          document.getElementById("sms-job-id").value = res.response.jobId;
        }
        toast(`SMS kabul edildi (Job ID: ${res.response.jobId})`, "ok");
      } catch (err) {
        out.classList.remove("hidden");
        out.textContent = err.message;
        toast(err.message, "error");
      } finally {
        btn.disabled = false;
      }
    };

    const runQuery = async (fn) => {
      const box = document.getElementById("sms-query-result");
      try { box.textContent = JSON.stringify(await fn(), null, 2); }
      catch (err) { box.textContent = err.message; toast(err.message, "error"); }
    };
    document.getElementById("btn-sms-report").onclick = () => runQuery(() => {
      const j = document.getElementById("sms-job-id").value.trim();
      return request("GET", `/api/sms/${acc.id}/reports${j ? `?jobId=${encodeURIComponent(j)}` : ""}`);
    });
    document.getElementById("btn-sms-stats").onclick = () => {
      const j = document.getElementById("sms-job-id").value.trim();
      if (!j) { warnField(document.getElementById("sms-job-id"), "İstatistik sorgulamak için geçerli bir Job ID girin.", "Eksik Bilgi Uyarısı"); return; }
      runQuery(() => request("GET", `/api/sms/${acc.id}/stats/${encodeURIComponent(j)}`));
    };
    document.getElementById("btn-sms-cancel").onclick = () => {
      const j = document.getElementById("sms-job-id").value.trim();
      if (!j) { warnField(document.getElementById("sms-job-id"), "İptal edilecek görev için geçerli bir Job ID girin.", "Eksik Bilgi Uyarısı"); return; }
      runQuery(() => request("POST", `/api/sms/${acc.id}/cancel/${encodeURIComponent(j)}`, {}));
    };
    document.getElementById("btn-sms-inbox").onclick = () => runQuery(() => request("GET", `/api/sms/${acc.id}/inbox`));
    document.getElementById("btn-sms-senders").onclick = () => runQuery(() => request("GET", `/api/accounts/${acc.id}/senders`));

    const loadBlacklist = async () => {
      try {
        const bl = await request("GET", `/api/sms/${acc.id}/blacklist`);
        const rows = (bl.localBlacklist || []).map((b) => `<tr><td class="mono">${esc(b.phoneNumber)}</td><td>${esc(b.reason || "-")}</td><td><button class="btn btn-danger btn-sm bl-del" data-id="${esc(b.id)}" type="button"><i class="fa-solid fa-fw fa-trash" aria-hidden="true"></i><span>Kaldır</span></button></td></tr>`).join("");
        document.getElementById("blacklist-table-wrap").innerHTML = `<table><thead><tr><th>Numara</th><th>Gerekçe</th><th>İşlem</th></tr></thead><tbody>${rows || `<tr><td colspan="3" class="muted">Yerel kara listede kayıt yok.</td></tr>`}</tbody></table>`;
        document.querySelectorAll(".bl-del").forEach((b) => {
          b.onclick = async () => { await request("DELETE", `/api/sms/${acc.id}/blacklist/${b.dataset.id}`); toast("Kara listeden kaldırıldı.", "ok"); await loadBlacklist(); };
        });
      } catch (err) {
        document.getElementById("blacklist-table-wrap").textContent = err.message;
      }
    };
    document.getElementById("blacklist-add-form").onsubmit = async (e) => {
      e.preventDefault();
      const phoneEl = document.getElementById("bl-phone");
      if (!isValidE164(phoneEl.value)) {
        warnField(phoneEl, "Kara liste numarası +905XXXXXXXXX (E.164) formatında olmalıdır.", "Numara Formatı Uyarısı");
        return;
      }
      try {
        await request("POST", `/api/sms/${acc.id}/blacklist`, {
          phoneNumber: phoneEl.value.trim(),
          reason: document.getElementById("bl-reason").value
        });
        toast("Numara yerel kara listeye eklendi.", "ok");
        phoneEl.value = "";
        await loadBlacklist();
      } catch (err) { toast(err.message, "error"); }
    };
    await loadBlacklist();
  }

  async function renderOtp(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "OTP"); return; }

    main.innerHTML = `
      <div class="card">
        <div class="card-header">
          <h3><i class="fa-solid fa-fw fa-key" aria-hidden="true"></i> OTP SMS Gönderimi</h3>
          <span class="badge ${acc.environment === "Production" ? "badge-prod" : "badge-sandbox"}">${esc(acc.environment)}</span>
        </div>
        <form id="otp-form" class="card-form" novalidate>
          <div class="form-row">
            <div class="field"><label for="otp-sender">Gönderici Başlığı</label><input id="otp-sender" value="${esc(acc.defaultSender || "TESTHEADER")}" required></div>
            <div class="field"><label for="otp-recipient">Alıcı Numara</label><input id="otp-recipient" placeholder="+905000000001" required></div>
            <div class="field"><label for="otp-purpose">İşlem Bağlamı</label><input id="otp-purpose" value="LOGIN_VERIFY"></div>
          </div>
          <div class="checkbox-row"><input id="otp-gen" type="checkbox" checked><label for="otp-gen">Güvenli CSPRNG tek kullanımlık kod üret (düz metin loglanmaz)</label></div>
          <div class="field"><label for="otp-text">Doğrudan OTP Metni (yukarıdaki seçenek kapalıysa aktif olur)</label><input id="otp-text" placeholder="Doğrulama kodunuz: 123456" disabled></div>
          <div class="form-actions">
            <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-paper-plane" aria-hidden="true"></i><span>OTP Gönder</span></button>
          </div>
        </form>
        <div id="otp-output" class="code-box hidden mt-12"></div>
      </div>`;

    const genChk = document.getElementById("otp-gen");
    const txtInput = document.getElementById("otp-text");
    const recInput = document.getElementById("otp-recipient");
    genChk.onchange = () => {
      txtInput.disabled = genChk.checked;
      if (genChk.checked) txtInput.value = "";
    };
    recInput.onblur = () => {
      if (recInput.value.trim() && !isValidTrGsm(recInput.value)) {
        toast("OTP gönderimi yalnızca Türkiye GSM numaralarını (+905XXXXXXXXX) destekler.", "warn", "Numara Formatı Uyarısı");
      }
    };

    document.getElementById("otp-form").onsubmit = async (e) => {
      e.preventDefault();
      const senderEl = document.getElementById("otp-sender");
      if (!senderEl.value.trim()) { warnField(senderEl, "Gönderici başlığı boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      if (!isValidTrGsm(recInput.value)) { warnField(recInput, "OTP gönderimi yalnızca Türkiye GSM numaralarını (+905XXXXXXXXX) destekler.", "Numara Formatı Uyarısı"); return; }
      if (!genChk.checked && !txtInput.value.trim()) { warnField(txtInput, "Otomatik kod üretimi kapalıyken doğrudan OTP metni girilmelidir.", "Eksik Alan Uyarısı"); return; }
      const out = document.getElementById("otp-output");
      try {
        const res = await request("POST", "/api/otp/send", {
          accountId: acc.id,
          sender: senderEl.value.trim(),
          recipient: recInput.value.trim(),
          purpose: document.getElementById("otp-purpose").value,
          generateChallenge: genChk.checked,
          text: genChk.checked ? null : (txtInput.value || null),
          idempotencyKey: newIdempotencyKey()
        });
        out.classList.remove("hidden");
        out.textContent = JSON.stringify(res, null, 2);
        toast("OTP gönderimi kabul edildi.", "ok", "OTP Onaylandı");
      } catch (err) {
        out.classList.remove("hidden");
        out.textContent = err.message;
        toast(err.message, "error", "OTP Hatası");
      }
    };
  }

  async function renderWhatsApp(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "WhatsApp"); return; }

    main.innerHTML = `
      <div class="alert alert-info">
        <div class="alert-body">
          <i class="fa-solid fa-fw fa-circle-info" aria-hidden="true"></i>
          <div><strong>Webhook Ayarı:</strong> WhatsApp webhook adresi NetGSM web panelindeki WhatsApp ayarlarından tanımlanır.</div>
        </div>
      </div>
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-brands fa-fw fa-whatsapp" aria-hidden="true"></i> WhatsApp Metin Mesajı</h3></div>
          <form id="wa-text-form" class="card-form" novalidate>
            <div class="form-row">
              <div class="field"><label for="wa-from">İşletme Numarası</label><input id="wa-from" placeholder="+908500000000" required></div>
              <div class="field"><label for="wa-to">Alıcı Numara</label><input id="wa-to" placeholder="+905000000001" required></div>
            </div>
            <div class="field"><label for="wa-msg">Mesaj</label><textarea id="wa-msg" required placeholder="WhatsApp mesaj metninizi yazın..."></textarea></div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-paper-plane" aria-hidden="true"></i><span>Metin Gönder</span></button>
            </div>
          </form>
        </div>
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-file-code" aria-hidden="true"></i> WhatsApp Şablon Mesajı</h3></div>
          <form id="wa-tpl-form" class="card-form" novalidate>
            <div class="form-row">
              <div class="field"><label for="wat-from">İşletme Numarası</label><input id="wat-from" placeholder="+908500000000" required></div>
              <div class="field"><label for="wat-to">Alıcı Numara</label><input id="wat-to" placeholder="+905000000001" required></div>
            </div>
            <div class="form-row">
              <div class="field"><label for="wat-name">Şablon Adı</label><input id="wat-name" required placeholder="otp_template"></div>
              <div class="field"><label for="wat-lang">Dil</label><input id="wat-lang" value="tr" required></div>
            </div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-paper-plane" aria-hidden="true"></i><span>Şablon Gönder</span></button>
            </div>
          </form>
        </div>
      </div>
      <div class="card">
        <div class="card-header">
          <h3><i class="fa-solid fa-fw fa-briefcase" aria-hidden="true"></i> Şablon &amp; İşletme Profili</h3>
          <div class="action-bar">
            <button id="wa-list-tpl" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-list" aria-hidden="true"></i><span>Şablonlar</span></button>
            <button id="wa-get-prof" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-id-card" aria-hidden="true"></i><span>İşletme Profili</span></button>
          </div>
        </div>
        <div id="wa-output" class="code-box">WhatsApp API yanıtı burada gösterilir.</div>
      </div>`;

    const show = (data) => { document.getElementById("wa-output").textContent = typeof data === "string" ? data : JSON.stringify(data, null, 2); };
    document.getElementById("wa-text-form").onsubmit = async (e) => {
      e.preventDefault();
      const fromEl = document.getElementById("wa-from");
      const toEl = document.getElementById("wa-to");
      const msgEl = document.getElementById("wa-msg");
      if (!isValidE164(fromEl.value)) { warnField(fromEl, "İşletme numarası E.164 (+90850XXXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      if (!isValidE164(toEl.value)) { warnField(toEl, "Alıcı numarası E.164 (+905XXXXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      if (!msgEl.value.trim()) { warnField(msgEl, "Mesaj içeriği boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      try { show(await request("POST", "/api/whatsapp/text", { accountId: acc.id, from: fromEl.value.trim(), to: toEl.value.trim(), text: msgEl.value, idempotencyKey: newIdempotencyKey() })); toast("WhatsApp mesajı gönderildi.", "ok"); }
      catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("wa-tpl-form").onsubmit = async (e) => {
      e.preventDefault();
      const fromEl = document.getElementById("wat-from");
      const toEl = document.getElementById("wat-to");
      const nameEl = document.getElementById("wat-name");
      if (!isValidE164(fromEl.value)) { warnField(fromEl, "İşletme numarası E.164 (+90850XXXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      if (!isValidE164(toEl.value)) { warnField(toEl, "Alıcı numarası E.164 (+905XXXXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      if (!nameEl.value.trim()) { warnField(nameEl, "Onaylı şablon adı boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      try { show(await request("POST", "/api/whatsapp/template", { accountId: acc.id, from: fromEl.value.trim(), to: toEl.value.trim(), templateName: nameEl.value.trim(), language: document.getElementById("wat-lang").value, idempotencyKey: newIdempotencyKey() })); toast("WhatsApp şablonu gönderildi.", "ok"); }
      catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("wa-list-tpl").onclick = async () => { try { show(await request("GET", `/api/whatsapp/${acc.id}/templates`)); } catch (err) { show(err.message); toast(err.message, "error"); } };
    document.getElementById("wa-get-prof").onclick = async () => { try { show(await request("GET", `/api/whatsapp/${acc.id}/profile`)); } catch (err) { show(err.message); toast(err.message, "error"); } };
  }

  async function renderIys(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "İYS"); return; }

    main.innerHTML = `
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-shield-halved" aria-hidden="true"></i> İYS İzin Kaydet</h3></div>
          <form id="iys-save-form" class="card-form" novalidate>
            <div class="form-row">
              <div class="field"><label for="iys-brand">Marka Kodu</label><input id="iys-brand" type="number" min="1" value="${esc(acc.defaultIysBrandCode || 123456)}" required></div>
              <div class="field"><label for="iys-rec">Alıcı</label><input id="iys-rec" placeholder="+905000000001" required></div>
            </div>
            <div class="form-row">
              <div class="field"><label for="iys-rtype">Alıcı Türü</label><select id="iys-rtype"><option value="BIREYSEL">BIREYSEL</option><option value="TACIR">TACIR</option></select></div>
              <div class="field"><label for="iys-type">Kanal</label><select id="iys-type"><option value="MESAJ">MESAJ</option><option value="ARAMA">ARAMA</option><option value="EPOSTA">EPOSTA</option></select></div>
              <div class="field"><label for="iys-status">Durum</label><select id="iys-status"><option value="ONAY">ONAY</option><option value="RET">RET</option></select></div>
            </div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-floppy-disk" aria-hidden="true"></i><span>İzni İYS'ye Kaydet</span></button>
            </div>
          </form>
        </div>
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-magnifying-glass" aria-hidden="true"></i> İYS İzin Sorgula</h3></div>
          <form id="iys-search-form" class="card-form" novalidate>
            <div class="form-row">
              <div class="field"><label for="iyss-brand">Marka Kodu</label><input id="iyss-brand" type="number" min="1" value="${esc(acc.defaultIysBrandCode || 123456)}" required></div>
              <div class="field"><label for="iyss-rec">Alıcı</label><input id="iyss-rec" placeholder="+905000000001" required></div>
            </div>
            <div class="form-row">
              <div class="field"><label for="iyss-rtype">Alıcı Türü</label><select id="iyss-rtype"><option value="BIREYSEL">BIREYSEL</option><option value="TACIR">TACIR</option></select></div>
              <div class="field"><label for="iyss-type">Kanal</label><select id="iyss-type"><option value="MESAJ">MESAJ</option><option value="ARAMA">ARAMA</option><option value="EPOSTA">EPOSTA</option></select></div>
            </div>
            <div class="form-actions">
              <button type="submit" class="btn btn-outline"><i class="fa-solid fa-fw fa-magnifying-glass" aria-hidden="true"></i><span>İzin Durumunu Sorgula</span></button>
            </div>
          </form>
        </div>
      </div>
      <div class="card"><div class="card-header"><h3><i class="fa-solid fa-fw fa-code" aria-hidden="true"></i> İYS Yanıtı</h3></div><div id="iys-output" class="code-box">Yanıt burada gösterilir.</div></div>`;

    const show = (d) => { document.getElementById("iys-output").textContent = typeof d === "string" ? d : JSON.stringify(d, null, 2); };
    document.getElementById("iys-save-form").onsubmit = async (e) => {
      e.preventDefault();
      const recEl = document.getElementById("iys-rec");
      const channel = document.getElementById("iys-type").value;
      if (channel === "EPOSTA" ? !isValidEmail(recEl.value) : !isValidE164(recEl.value)) {
        warnField(recEl, channel === "EPOSTA" ? "E-posta kanalı için geçerli bir e-posta adresi girin." : "Alıcı numarası E.164 (+905XXXXXXXXX) formatında olmalıdır.", "Alıcı Formatı Uyarısı");
        return;
      }
      try {
        show(await request("POST", "/api/iys/consents", {
          accountId: acc.id,
          brandCode: Number(document.getElementById("iys-brand").value),
          path: "SMSAPI",
          permissions: [{
            recipient: recEl.value.trim(),
            recipientType: document.getElementById("iys-rtype").value,
            type: channel,
            status: document.getElementById("iys-status").value,
            source: "HS_WEB"
          }]
        }));
        toast("İYS izni kaydedildi.", "ok");
      } catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("iys-search-form").onsubmit = async (e) => {
      e.preventDefault();
      const recEl = document.getElementById("iyss-rec");
      const channel = document.getElementById("iyss-type").value;
      if (channel === "EPOSTA" ? !isValidEmail(recEl.value) : !isValidE164(recEl.value)) {
        warnField(recEl, channel === "EPOSTA" ? "E-posta sorgusu için geçerli bir e-posta adresi girin." : "Alıcı numarası E.164 (+905XXXXXXXXX) formatında olmalıdır.", "Alıcı Formatı Uyarısı");
        return;
      }
      try {
        show(await request("POST", "/api/iys/consents/search", {
          accountId: acc.id,
          brandCode: Number(document.getElementById("iyss-brand").value),
          recipient: recEl.value.trim(),
          recipientType: document.getElementById("iyss-rtype").value,
          type: channel
        }));
      } catch (err) { show(err.message); toast(err.message, "error"); }
    };
  }

  async function renderVoice(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "Sesli Mesaj"); return; }

    main.innerHTML = `
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-microphone" aria-hidden="true"></i> Sesli Mesaj Başlat</h3></div>
          <form id="voice-send-form" class="card-form" novalidate>
            <div class="field"><label for="v-text">Okutulacak Metin (TTS)</label><textarea id="v-text" placeholder="Onaylamak için 1'e basınız..."></textarea></div>
            <div class="field"><label for="v-audio">veya Yüklü Audio ID</label><input id="v-audio" placeholder="Opsiyonel"></div>
            <div class="field"><label for="v-rec">Alıcı Numaralar</label><textarea id="v-rec" placeholder="+905000000001 (her satıra bir numara)" required></textarea></div>
            <div class="checkbox-row"><input id="v-key" type="checkbox"><label for="v-key">DTMF Tuşlama Kaydı Al</label></div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-phone-volume" aria-hidden="true"></i><span>Sesli Mesaj Başlat</span></button>
            </div>
          </form>
        </div>
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-file-audio" aria-hidden="true"></i> Ses Dosyası Yükle</h3></div>
          <form id="voice-upload-form" class="card-form" novalidate>
            <div class="field"><label for="v-file">Ses Dosyası (.wav)</label><input id="v-file" type="file" accept=".wav,audio/wav" required></div>
            <p class="muted text-sm">Yüklenen ses dosyası için NetGSM tarafından dönen Audio ID değerini soldaki forma girerek dinamik çağrı başlatabilirsiniz.</p>
            <div class="form-actions">
              <button type="submit" class="btn btn-outline"><i class="fa-solid fa-fw fa-upload" aria-hidden="true"></i><span>Dosyayı Yükle</span></button>
            </div>
          </form>
        </div>
      </div>
      <div class="card"><div class="card-header"><h3><i class="fa-solid fa-fw fa-code" aria-hidden="true"></i> Sesli Mesaj API Yanıtı</h3></div><div id="voice-output" class="code-box">Yanıt burada gösterilir.</div></div>`;

    const show = (d) => { document.getElementById("voice-output").textContent = typeof d === "string" ? d : JSON.stringify(d, null, 2); };
    document.getElementById("voice-send-form").onsubmit = async (e) => {
      e.preventDefault();
      const recEl = document.getElementById("v-rec");
      const recs = recEl.value.split(/\r?\n|,/).map((x) => x.trim()).filter(Boolean);
      const txt = document.getElementById("v-text").value.trim();
      const aid = document.getElementById("v-audio").value.trim();
      if (!txt && !aid) { warnField(document.getElementById("v-text"), "Sesli mesaj için okutulacak metin (TTS) veya Audio ID girilmelidir.", "Eksik Alan Uyarısı"); return; }
      if (!recs.length || recs.some((r) => !isValidE164(r))) { warnField(recEl, "Alıcı numaralar E.164 (+905XXXXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      try {
        show(await request("POST", "/api/voice/send", {
          accountId: acc.id,
          text: txt || null,
          audioId: aid || null,
          recipients: recs,
          captureKeyPress: document.getElementById("v-key").checked,
          idempotencyKey: newIdempotencyKey()
        }));
        toast("Sesli mesaj başlatıldı.", "ok");
      } catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("voice-upload-form").onsubmit = async (e) => {
      e.preventDefault();
      const fileEl = document.getElementById("v-file");
      const f = fileEl.files[0];
      if (!f) { warnField(fileEl, "Lütfen yüklenecek bir .wav ses dosyası seçin.", "Dosya Uyarısı"); return; }
      if (!f.name.toLowerCase().endsWith(".wav") || f.size > 4 * 1024 * 1024) {
        warnField(fileEl, "Ses dosyası yalnızca .wav formatında ve en fazla 4 MB olabilir.", "Dosya Uyarısı");
        return;
      }
      const fd = new FormData();
      fd.append("accountId", acc.id);
      fd.append("file", f);
      try { show(await request("POST", "/api/voice/upload", fd)); toast("Ses dosyası yüklendi.", "ok"); }
      catch (err) { show(err.message); toast(err.message, "error"); }
    };
  }

  async function renderFax(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "Faks"); return; }

    main.innerHTML = `
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-file-arrow-up" aria-hidden="true"></i> 1. Aşama: Faks Belgesi Yükle</h3></div>
          <form id="fax-upload-form" class="card-form" novalidate>
            <div class="field"><label for="fax-ref-up">Referans ID</label><input id="fax-ref-up" class="mono" value="fax-${Date.now()}" required></div>
            <div class="field"><label for="fax-file">Faks Belgesi</label><input id="fax-file" type="file" required></div>
            <div class="form-actions">
              <button type="submit" class="btn btn-outline"><i class="fa-solid fa-fw fa-upload" aria-hidden="true"></i><span>Belgeyi Yükle</span></button>
            </div>
          </form>
        </div>
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-fax" aria-hidden="true"></i> 2. Aşama: Faks Gönder &amp; Gelen Fakslar</h3></div>
          <form id="fax-send-form" class="card-form" novalidate>
            <div class="field"><label for="fax-ref-send">Yüklenen Referans ID</label><input id="fax-ref-send" class="mono" placeholder="1. aşamadan dönen referans" required></div>
            <div class="field"><label for="fax-rec">Alıcı Faks Numaraları</label><input id="fax-rec" placeholder="+903120000000" required></div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-paper-plane" aria-hidden="true"></i><span>Faks Gönder</span></button>
              <button id="fax-incoming-btn" type="button" class="btn btn-outline"><i class="fa-solid fa-fw fa-inbox" aria-hidden="true"></i><span>Gelen Fakslar</span></button>
            </div>
          </form>
        </div>
      </div>
      <div class="card"><div class="card-header"><h3><i class="fa-solid fa-fw fa-code" aria-hidden="true"></i> Faks API Yanıtı</h3></div><div id="fax-output" class="code-box">Yanıt burada gösterilir.</div></div>`;

    const show = (d) => { document.getElementById("fax-output").textContent = typeof d === "string" ? d : JSON.stringify(d, null, 2); };
    document.getElementById("fax-upload-form").onsubmit = async (e) => {
      e.preventDefault();
      const refId = document.getElementById("fax-ref-up").value.trim();
      const fileEl = document.getElementById("fax-file");
      const f = fileEl.files[0];
      if (!refId) { warnField(document.getElementById("fax-ref-up"), "Referans ID boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      if (!f) { warnField(fileEl, "Lütfen yüklenecek faks belgesini seçin.", "Dosya Uyarısı"); return; }
      const allowedExt = [".pdf", ".jpg", ".jpeg", ".png", ".doc", ".docx", ".xls", ".xlsx"];
      const okExt = allowedExt.some((ext) => f.name.toLowerCase().endsWith(ext));
      if (!okExt || f.size > 8 * 1024 * 1024) {
        warnField(fileEl, "Faks belgesi .pdf, .jpg, .png, .doc, .docx, .xls veya .xlsx formatında ve en fazla 8 MB olmalıdır.", "Dosya Uyarısı");
        return;
      }
      const fd = new FormData();
      fd.append("accountId", acc.id);
      fd.append("referenceId", refId);
      fd.append("file", f);
      try { show(await request("POST", "/api/fax/upload", fd)); document.getElementById("fax-ref-send").value = refId; toast("Faks belgesi yüklendi.", "ok"); }
      catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("fax-send-form").onsubmit = async (e) => {
      e.preventDefault();
      const refEl = document.getElementById("fax-ref-send");
      const recEl = document.getElementById("fax-rec");
      const recs = recEl.value.split(",").map((x) => x.trim()).filter(Boolean);
      if (!refEl.value.trim()) { warnField(refEl, "Önce yüklenen belgeye ait Referans ID girilmelidir.", "Eksik Alan Uyarısı"); return; }
      if (!recs.length || recs.some((r) => !isValidE164(r))) { warnField(recEl, "Alıcı faks numaraları E.164 (+90312XXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      try { show(await request("POST", "/api/fax/send", { accountId: acc.id, referenceId: refEl.value.trim(), recipients: recs, idempotencyKey: newIdempotencyKey() })); toast("Faks gönderimi başlatıldı.", "ok"); }
      catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("fax-incoming-btn").onclick = async () => {
      try { show(await request("GET", `/api/fax/${acc.id}/incoming`)); } catch (err) { show(err.message); toast(err.message, "error"); }
    };
  }

  async function renderTelephony(main) {
    const acc = getSelectedAccount();
    if (!acc) { renderNoAccountState(main, "Sabit Telefon & Netsantral"); return; }

    main.innerHTML = `
      <div class="alert alert-info">
        <div class="alert-body">
          <i class="fa-solid fa-fw fa-circle-info" aria-hidden="true"></i>
          <div><strong>Santral Webhook Bilgisi:</strong> Santral webhook aboneliği Netsipp panelinden tanımlanır; gelen çağrı ve CDR bildirimleri <code>/api/webhooks/inbound/netsipp</code> adresine iletilir.</div>
        </div>
      </div>
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-phone-volume" aria-hidden="true"></i> Netsantral / Netsipp Çağrı Başlat</h3></div>
          <form id="pbx-originate-form" class="card-form" novalidate>
            <div class="form-row">
              <div class="field"><label for="pbx-ext">Dahili (Extension)</label><input id="pbx-ext" placeholder="1001" required></div>
              <div class="field"><label for="pbx-called">Aranacak Numara</label><input id="pbx-called" placeholder="+905000000001" required></div>
            </div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-phone" aria-hidden="true"></i><span>Çağrı Başlat</span></button>
            </div>
          </form>
        </div>
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-headset" aria-hidden="true"></i> Sabit Telefon &amp; CDR Sorguları</h3></div>
          <p class="muted text-sm" style="margin-top:0;">Aktif NetGSM hesabına ait sabit telefon görüşme detaylarını, telesekreter mesajlarını ve Netsipp santral CDR kayıtlarını sorgulayın.</p>
          <div class="form-actions">
            <button id="ll-calls-btn" class="btn btn-outline" type="button"><i class="fa-solid fa-fw fa-list-ul" aria-hidden="true"></i><span>Görüşme Kayıtları</span></button>
            <button id="ll-vm-btn" class="btn btn-outline" type="button"><i class="fa-solid fa-fw fa-voicemail" aria-hidden="true"></i><span>Telesekreter</span></button>
            <button id="pbx-cdr-btn" class="btn btn-outline" type="button"><i class="fa-solid fa-fw fa-table" aria-hidden="true"></i><span>Netsipp CDR</span></button>
          </div>
        </div>
      </div>
      <div class="card"><div class="card-header"><h3><i class="fa-solid fa-fw fa-code" aria-hidden="true"></i> Sabit Telefon &amp; Santral API Yanıtı</h3></div><div id="tel-output" class="code-box">Yanıt burada gösterilir.</div></div>`;

    const show = (d) => { document.getElementById("tel-output").textContent = typeof d === "string" ? d : JSON.stringify(d, null, 2); };
    document.getElementById("pbx-originate-form").onsubmit = async (e) => {
      e.preventDefault();
      const extEl = document.getElementById("pbx-ext");
      const calledEl = document.getElementById("pbx-called");
      if (!extEl.value.trim()) { warnField(extEl, "Dahili numara (Extension) boş bırakılamaz.", "Eksik Alan Uyarısı"); return; }
      if (!isValidE164(calledEl.value)) { warnField(calledEl, "Aranacak numara E.164 (+905XXXXXXXXX) formatında olmalıdır.", "Numara Formatı Uyarısı"); return; }
      try { show(await request("POST", "/api/netsantral/originate", { accountId: acc.id, extension: extEl.value.trim(), called: calledEl.value.trim(), idempotencyKey: newIdempotencyKey() })); toast("Çağrı tetiklendi.", "ok"); }
      catch (err) { show(err.message); toast(err.message, "error"); }
    };
    document.getElementById("ll-calls-btn").onclick = async () => { try { show(await request("GET", `/api/landline/${acc.id}/calls`)); } catch (err) { show(err.message); toast(err.message, "error"); } };
    document.getElementById("ll-vm-btn").onclick = async () => { try { show(await request("GET", `/api/landline/${acc.id}/voicemail`)); } catch (err) { show(err.message); toast(err.message, "error"); } };
    document.getElementById("pbx-cdr-btn").onclick = async () => { try { show(await request("GET", `/api/netsantral/${acc.id}/calls`)); } catch (err) { show(err.message); toast(err.message, "error"); } };
  }

  async function renderReports(main) {
    main.innerHTML = `
      <div class="card">
        <div class="card-header">
          <h3><i class="fa-solid fa-fw fa-table-list" aria-hidden="true"></i> İşlem Geçmişi &amp; Raporlama</h3>
          <form id="rep-filter-form" class="action-bar">
            <input id="rep-search" class="filter-input" placeholder="Job ID / Correlation / Hedef...">
            <select id="rep-service" class="filter-select"><option value="">Tüm Hizmetler</option><option>SMS</option><option>OTP</option><option>WHATSAPP</option><option>VOICE</option><option>FAX</option><option>NETSANTRAL</option></select>
            <button id="rep-filter-btn" class="btn btn-primary btn-sm" type="submit"><i class="fa-solid fa-fw fa-filter" aria-hidden="true"></i><span>Filtrele</span></button>
            ${hasPermission("reports.export") ? `<button id="rep-export-btn" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-file-csv" aria-hidden="true"></i><span>CSV İndir</span></button>` : ""}
          </form>
        </div>
        <div id="rep-table" class="table-wrap"></div>
      </div>`;

    const load = async () => {
      const q = document.getElementById("rep-search").value.trim();
      const s = document.getElementById("rep-service").value;
      const params = new URLSearchParams();
      if (q) params.set("search", q);
      if (s) params.set("service", s);
      const res = await request("GET", `/api/reports/operations?${params.toString()}`);
      const rows = (res.items || []).map((o) => `
        <tr>
          <td class="mono nowrap">${esc(formatTrDate(o.createdAt))}</td>
          <td><strong>${esc(o.service)}</strong> <span class="muted">/ ${esc(o.action)}</span></td>
          <td><span class="badge ${o.environment === "Production" ? "badge-prod" : "badge-sandbox"}">${esc(o.environment)}</span></td>
          <td>${statusBadge(o.status)}</td>
          <td class="mono">${esc(o.maskedTarget)}</td>
          <td class="nowrap">${esc(o.acceptedCount)}/${esc(o.recipientCount)} (${esc(o.totalSegments)} seg)</td>
          <td><code>${esc(o.providerJobId || "-")}</code></td>
          <td class="mono">${esc(o.errorCode || "-")}</td>
        </tr>`).join("");
      document.getElementById("rep-table").innerHTML = `<table><thead><tr><th>Tarih (+03:00)</th><th>Hizmet</th><th>Ortam</th><th>Durum</th><th>Hedef</th><th>Kabul/Seg</th><th>Job ID</th><th>Hata</th></tr></thead><tbody>${rows || `<tr><td colspan="8" class="empty-state"><i class="fa-solid fa-fw fa-folder-open" aria-hidden="true"></i>Filtreye uygun işlem bulunamadı.</td></tr>`}</tbody></table>`;
    };

    document.getElementById("rep-filter-form").onsubmit = (e) => { e.preventDefault(); load(); };
    document.getElementById("rep-service").onchange = load;
    const expBtn = document.getElementById("rep-export-btn");
    if (expBtn) {
      expBtn.onclick = async () => {
        try { await downloadCsv("/api/reports/operations/export.csv", "netgsm_operations.csv"); toast("CSV indirildi (formül enjeksiyonu korumalı).", "ok"); }
        catch (err) { toast(err.message, "error"); }
      };
    }
    await load();
  }

  async function renderWebhooks(main) {
    const acc = getSelectedAccount();
    let eventsHtml = "";
    if (hasPermission("webhooks.manage")) {
      const res = await request("GET", "/api/webhooks/events");
      eventsHtml = (res.items || []).map((w) => `
        <tr>
          <td class="mono nowrap">${esc(formatTrDate(w.receivedAtUtc))}</td>
          <td><strong>${esc(w.source)}</strong></td>
          <td><code>${esc(w.externalEventId)}</code></td>
          <td>${statusBadge(w.status)}</td>
          <td>${esc(w.attempts)}</td>
          <td>${w.status === "DeadLettered" ? `<button class="btn btn-outline btn-sm wh-replay" data-id="${esc(w.id)}" type="button"><i class="fa-solid fa-fw fa-rotate-right" aria-hidden="true"></i><span>Tekrar İşle</span></button>` : "-"}</td>
        </tr>`).join("");
    }

    main.innerHTML = `
      ${!acc ? `<div class="alert alert-warn"><div class="alert-body"><i class="fa-solid fa-fw fa-triangle-exclamation" aria-hidden="true"></i><span>SMS webhook kaydı için önce <strong>Hesaplar &amp; Entegrasyon</strong> ekranından bir NetGSM hesabı tanımlayın.</span></div></div>` : ""}
      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-link" aria-hidden="true"></i> SMS Webhook Kaydı</h3></div>
        <form id="wh-reg-form" class="card-form">
          <div class="form-row">
            <div class="field"><label for="wh-kind">Tür</label><select id="wh-kind" ${!acc ? "disabled" : ""}><option value="report">İletim Raporu (/webhooks/report)</option><option value="inbox">Gelen SMS (/webhooks/inbox)</option></select></div>
            <div class="field"><label for="wh-url">Public HTTPS Webhook URL</label><input id="wh-url" placeholder="https://example.com/api/webhooks/inbound/sms" required ${!acc ? "disabled" : ""}></div>
            <div class="field"><label for="wh-hdr">Özel Doğrulama Başlığı (Opsiyonel)</label><input id="wh-hdr" placeholder="X-NetGSM-Webhook-Secret: secret123" ${!acc ? "disabled" : ""}></div>
          </div>
          <div class="form-actions">
            <button type="submit" class="btn btn-primary" ${!acc ? "disabled" : ""}><i class="fa-solid fa-fw fa-floppy-disk" aria-hidden="true"></i><span>Webhook Kaydet</span></button>
          </div>
        </form>
      </div>
      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-bolt" aria-hidden="true"></i> Gelen Webhook Olayları &amp; Dead-Letter Kuyruğu</h3></div>
        <div class="table-wrap"><table>
          <thead><tr><th>Tarih (+03:00)</th><th>Kaynak</th><th>Event ID</th><th>Durum</th><th>Deneme</th><th>İşlem</th></tr></thead>
          <tbody>${eventsHtml || `<tr><td colspan="6" class="empty-state"><i class="fa-solid fa-fw fa-satellite-dish" aria-hidden="true"></i>Henüz webhook olayı alınmadı.</td></tr>`}</tbody>
        </table></div>
      </div>`;

    document.getElementById("wh-reg-form").onsubmit = async (e) => {
      e.preventDefault();
      if (!acc) return;
      const kind = document.getElementById("wh-kind").value;
      try {
        await request("POST", `/api/webhooks/sms/${kind}`, {
          accountId: acc.id,
          url: document.getElementById("wh-url").value,
          headers: document.getElementById("wh-hdr").value || null
        });
        toast("Webhook kaydedildi.", "ok");
      } catch (err) { toast(err.message, "error"); }
    };

    main.querySelectorAll(".wh-replay").forEach((b) => {
      b.onclick = async () => {
        try { await request("POST", `/api/webhooks/events/${b.dataset.id}/replay`, {}); toast("DLQ olayı yeniden işlendi.", "ok"); await navigate("webhooks"); }
        catch (err) { toast(err.message, "error"); }
      };
    });
  }

  async function renderErrors(main) {
    main.innerHTML = `
      <div class="card">
        <div class="card-header">
          <h3><i class="fa-solid fa-fw fa-circle-exclamation" aria-hidden="true"></i> Hata Kodu Kataloğu</h3>
          <form id="err-filter-form" class="action-bar">
            <input id="err-search" class="filter-input" placeholder="Kod, mesaj veya provider kodu ara...">
            <select id="err-cat" class="filter-select"><option value="">Tüm Kategoriler</option></select>
            <button id="err-search-btn" class="btn btn-primary btn-sm" type="submit"><i class="fa-solid fa-fw fa-magnifying-glass" aria-hidden="true"></i><span>Ara</span></button>
          </form>
        </div>
        <div id="err-count" class="muted text-sm mb-10"></div>
        <div id="err-table" class="table-wrap"></div>
      </div>`;

    const load = async (populateCats = false) => {
      const q = document.getElementById("err-search").value.trim();
      const c = document.getElementById("err-cat").value;
      const params = new URLSearchParams();
      if (q) params.set("q", q);
      if (c) params.set("category", c);
      const res = await request("GET", `/api/errors?${params.toString()}`);
      if (populateCats) {
        const sel = document.getElementById("err-cat");
        sel.innerHTML = `<option value="">Tüm Kategoriler</option>` + (res.categories || []).map((cat) => `<option value="${esc(cat)}">${esc(cat)}</option>`).join("");
      }
      document.getElementById("err-count").textContent = `Toplam ${res.total} kayıtlı hata kodu`;
      const rows = (res.errors || []).map((e) => `
        <tr>
          <td><code>${esc(e.code)}</code></td>
          <td><strong>${esc(e.category)}</strong></td>
          <td>${severityBadge(e.severity)}</td>
          <td class="mono">${esc(e.httpStatusCode)}</td>
          <td>${esc(e.messageTr)}<br><small class="muted">${esc(e.technicalDescription)}</small></td>
          <td>${e.retryable ? `<span class="inline-nowrap"><i class="fa-solid fa-fw fa-check text-success" aria-hidden="true"></i> Evet</span>` : `<span class="inline-nowrap"><i class="fa-solid fa-fw fa-xmark muted" aria-hidden="true"></i> Hayır</span>`}</td>
        </tr>`).join("");
      document.getElementById("err-table").innerHTML = `<table><thead><tr><th>Kod</th><th>Kategori</th><th>Önem</th><th>HTTP</th><th>Açıklama</th><th>Retry</th></tr></thead><tbody>${rows}</tbody></table>`;
    };

    document.getElementById("err-filter-form").onsubmit = (e) => { e.preventDefault(); load(false); };
    document.getElementById("err-cat").onchange = () => load(false);
    await load(true);
  }

  async function renderAdmin(main) {
    if (!hasPermission("users.manage")) {
      main.innerHTML = `<div class="alert alert-error" role="alert"><div class="alert-body"><i class="fa-solid fa-fw fa-lock" aria-hidden="true"></i><div><strong>Yetkisiz Erişim (NGSDK-PERM-0001):</strong> Sistem yönetimi yalnızca Administrator ve SuperAdmin rollerine açıktır.</div></div></div>`;
      return;
    }

    const [usersRes, auditRes, diagRes] = await Promise.all([
      request("GET", "/api/admin/users"),
      request("GET", "/api/admin/audit-logs?size=25"),
      request("GET", "/api/dashboard/diagnostics")
    ]);

    const userRows = (usersRes.users || []).map((u) => `
      <tr>
        <td><strong>${esc(u.username)}</strong><br><small class="muted">${esc(u.email)}</small></td>
        <td><span class="badge badge-info">${esc(u.role)}</span></td>
        <td>${u.isActive ? `<span class="badge badge-ok">Aktif</span>` : `<span class="badge badge-danger">Pasif</span>`} ${u.isLocked ? `<span class="badge badge-warn">Kilitli</span>` : ""}</td>
        <td class="mono nowrap">${esc(formatTrDate(u.lastLoginUtc))}</td>
      </tr>`).join("");

    const auditRows = (auditRes.items || []).map((a) => `
      <tr>
        <td class="mono nowrap">${esc(formatTrDate(a.timestampUtc))}</td>
        <td><strong>${esc(a.username)}</strong></td>
        <td><code>${esc(a.action)}</code></td>
        <td>${a.success ? `<span class="badge badge-ok">OK</span>` : `<span class="badge badge-danger">${esc(a.errorCode || "FAIL")}</span>`}</td>
        <td>${esc(a.detailsMasked || "-")}</td>
      </tr>`).join("");

    main.innerHTML = `
      <div class="grid grid-2">
        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-power-off" aria-hidden="true"></i> Acil Durdurma (Kill Switch) &amp; Yedekleme</h3></div>
          <p class="muted text-sm" style="margin-top:0;">Acil durumlarda tüm hesaplardan giden ücretli işlemleri anında durdurun veya SQL Server yedeği alın.</p>
          <div class="action-bar">
            <button id="btn-kill-on" class="btn btn-danger btn-sm" type="button"><i class="fa-solid fa-fw fa-ban" aria-hidden="true"></i><span>Acil Durdurmayı AÇ</span></button>
            <button id="btn-kill-off" class="btn btn-success btn-sm" type="button"><i class="fa-solid fa-fw fa-play" aria-hidden="true"></i><span>Acil Durdurmayı KAPAT</span></button>
            <button id="btn-db-backup" class="btn btn-outline btn-sm" type="button"><i class="fa-solid fa-fw fa-database" aria-hidden="true"></i><span>Veritabanı Yedeği Al</span></button>
          </div>
          <div class="diag-grid">
            <div class="diag-item"><span>Panel Sürümü</span><strong>v${esc(diagRes.version)}</strong></div>
            <div class="diag-item"><span>SDK Sürümü</span><strong>v${esc(diagRes.sdkVersion)}</strong></div>
            <div class="diag-item"><span>Çalışma Ortamı</span><strong>${esc(diagRes.runtime)}</strong></div>
            <div class="diag-item"><span>Hata Kataloğu</span><strong>${esc(diagRes.registeredErrorCodes)} Kod</strong></div>
          </div>
        </div>

        <div class="card">
          <div class="card-header"><h3><i class="fa-solid fa-fw fa-user-plus" aria-hidden="true"></i> Yeni Panel Kullanıcısı Oluştur</h3></div>
          <form id="user-create-form" class="card-form">
            <div class="form-row">
              <div class="field"><label for="u-name">Kullanıcı Adı</label><input id="u-name" required></div>
              <div class="field"><label for="u-email">E-posta</label><input id="u-email" type="email" required></div>
            </div>
            <div class="form-row">
              <div class="field"><label for="u-pass">Parola (En az 10 karakter)</label><input id="u-pass" type="password" minlength="10" required></div>
              <div class="field"><label for="u-role">Rol</label>
                <select id="u-role"><option>Operator</option><option>ReportingUser</option><option>ReadOnlyUser</option><option>Administrator</option></select>
              </div>
            </div>
            <div class="form-actions">
              <button type="submit" class="btn btn-primary"><i class="fa-solid fa-fw fa-user-check" aria-hidden="true"></i><span>Kullanıcı Oluştur</span></button>
            </div>
          </form>
        </div>
      </div>

      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-users" aria-hidden="true"></i> Kullanıcılar</h3></div>
        <div class="table-wrap"><table><thead><tr><th>Kullanıcı</th><th>Rol</th><th>Durum</th><th>Son Giriş (+03:00)</th></tr></thead><tbody>${userRows}</tbody></table></div>
      </div>

      <div class="card">
        <div class="card-header"><h3><i class="fa-solid fa-fw fa-clipboard-list" aria-hidden="true"></i> Son Denetim Kayıtları (Audit Log)</h3></div>
        <div class="table-wrap"><table><thead><tr><th>Tarih (+03:00)</th><th>Kullanıcı</th><th>İşlem</th><th>Sonuç</th><th>Detay (Maskeli)</th></tr></thead><tbody>${auditRows}</tbody></table></div>
      </div>`;

    document.getElementById("btn-kill-on").onclick = async () => {
      if (!await confirmDialog("Acil Durdurma", "Tüm giden ücretli işlemler anında durdurulacak. Onaylıyor musunuz?")) return;
      await request("POST", "/api/admin/emergency-stop", { enabled: true });
      setEmergencyBadge(true);
      toast("Acil gönderim durdurma kilidi AKTİF edildi.", "ok");
    };
    document.getElementById("btn-kill-off").onclick = async () => {
      await request("POST", "/api/admin/emergency-stop", { enabled: false });
      setEmergencyBadge(false);
      toast("Acil gönderim durdurma kilidi kapatıldı.", "ok");
    };
    document.getElementById("btn-db-backup").onclick = async () => {
      try {
        const res = await request("POST", "/api/admin/backup", {});
        toast(`${res.verified ? "Yedek alındı ve doğrulandı" : "Yedek alındı, doğrulanamadı"}: ${res.fileName}`, res.verified ? "ok" : "warn");
      } catch (err) { toast(err.message, "error"); }
    };
    document.getElementById("user-create-form").onsubmit = async (e) => {
      e.preventDefault();
      try {
        await request("POST", "/api/admin/users", {
          username: document.getElementById("u-name").value,
          email: document.getElementById("u-email").value,
          password: document.getElementById("u-pass").value,
          role: document.getElementById("u-role").value,
          assignedAccountIds: state.selectedAccountId ? [state.selectedAccountId] : []
        });
        toast("Kullanıcı oluşturuldu.", "ok");
        await navigate("admin");
      } catch (err) { toast(err.message, "error"); }
    };
  }

  document.getElementById("login-form").onsubmit = async (e) => {
    e.preventDefault();
    const errEl = document.getElementById("login-error");
    errEl.classList.add("hidden");
    const btn = document.getElementById("login-submit");
    btn.disabled = true;
    try {
      const res = await request("POST", "/api/auth/login", {
        username: document.getElementById("login-username").value,
        password: document.getElementById("login-password").value
      });
      setToken(res.accessToken);
      await enterPanel();
    } catch (err) {
      errEl.innerHTML = `<div class="alert-body"><i class="fa-solid fa-fw fa-circle-exclamation" aria-hidden="true"></i><span>${esc(err.message)}</span></div>`;
      errEl.classList.remove("hidden");
    } finally {
      btn.disabled = false;
    }
  };

  document.querySelectorAll(".nav-item").forEach((btn) => {
    btn.onclick = () => navigate(btn.dataset.page);
  });

  document.getElementById("global-account-select").onchange = (e) => {
    state.selectedAccountId = e.target.value;
    renderAccountPicker();
    navigate(state.currentPage);
  };

  document.getElementById("logout-btn").onclick = async () => {
    await request("POST", "/api/auth/logout", {}).catch((err) => toast(err.message, "error"));
    setToken("");
    showLogin();
    toast("Güvenli çıkış yapıldı.", "info");
  };

  document.getElementById("menu-toggle").onclick = () => {
    const isOpen = document.getElementById("sidebar").classList.contains("open");
    setSidebarOpen(!isOpen);
  };

  document.getElementById("sidebar-backdrop").onclick = () => setSidebarOpen(false);

  window.addEventListener("netgsm:unauthorized", () => showLogin());

  setInterval(() => {
    const el = document.getElementById("footer-time");
    if (el) el.textContent = new Date().toLocaleString("tr-TR", { timeZone: "Europe/Istanbul" }) + " (TRT +03:00)";
  }, 1000);

  if (getToken()) {
    enterPanel().catch(() => showLogin());
  } else {
    showLogin();
  }
})();
