// The feedback form: sends by email (through FormSubmit) or opens a pre-filled GitHub issue.
// PinList's Settings opens this page as feedback?v=2.8.0&os=Android, which fills in the Device field.
// Email can carry up to 3 attachments. Same pattern as the form on the OBD-II simulator's site.
(function () {
    "use strict";

    // The site has no server, so FormSubmit (formsubmit.co) relays the form to email.
    // The address is FormSubmit's alias of the maintainer's email, so the email isn't public.
    const ENDPOINT = "https://formsubmit.co/ajax/c1b44d8c0e8e8c7d5eb802ea9cf41123";
    // FormSubmit's AJAX endpoint drops file fields, so a message with attachments goes to the plain endpoint
    // as an ordinary form post. FormSubmit then sends the browser back here with &sent=1.
    const FORM = "https://formsubmit.co/c1b44d8c0e8e8c7d5eb802ea9cf41123";
    const REPO = "https://github.com/FilipRaic/pin-list";

    const KINDS = {
        bug: {prefix: "Bug", label: "bug"},
        idea: {prefix: "Idea", label: "enhancement"},
        question: {prefix: "Question", label: "question"},
        other: {prefix: "Feedback", label: ""},
    };

    // what the form says and does for each "Send via" choice
    const VIA = {
        email: {note: "Sent straight to the developer's inbox. No account needed.", button: "Send"},
        github: {note: "Opens a pre-filled public issue on GitHub. You need a GitHub account.", button: "Continue on GitHub"},
    };

    // Attachments, email only. Photos are redrawn on a canvas, which makes them smaller and drops their
    // EXIF data (the GPS position too). Other files go as they are, within the type and size limits.
    const MAX_FILES = 3;
    const MAX_BYTES = 8 * 1024 * 1024;
    const MAX_SIDE = 1600;
    const IMAGE = /^image\/(jpeg|png|webp)$/;
    const OTHER = /\.(pdf|txt|csv|log)$/i;

    const form = document.getElementById("feedbackForm");
    const status = document.getElementById("status");
    const send = document.getElementById("send");
    const thanks = document.getElementById("thanks");
    const files = document.getElementById("files");
    const fileList = document.getElementById("fileList");
    const f = form.elements;
    const via = () => f.via.value;

    function setStatus(text, error) {
        status.textContent = text;
        status.classList.toggle("error", !!error);
    }

    function showVia() {
        const v = VIA[via()];
        setStatus(v.note);
        send.textContent = v.button;
        document.getElementById("emailField").hidden = via() !== "email";
        document.getElementById("filesField").hidden = via() !== "email";
        document.getElementById("githubHint").hidden = via() !== "github";
    }

    const sizeText = (n) => n < 1024 * 1024
        ? `${Math.max(1, Math.round(n / 1024))} KB`
        : `${(n / 1024 / 1024).toFixed(1)} MB`;

    const allowed = (file) => IMAGE.test(file.type) || OTHER.test(file.name);

    // the chosen files with their sizes, the ones that can't be sent in red
    function listFiles() {
        fileList.replaceChildren(...Array.from(files.files).map((file) => {
            const li = document.createElement("li");
            if (!allowed(file)) li.className = "bad";
            const name = document.createElement("span");
            name.textContent = file.name;
            const size = document.createElement("span");
            size.textContent = allowed(file) ? sizeText(file.size) : "Not supported";
            li.append(name, size);
            return li;
        }));
    }

    // a photo redrawn at most MAX_SIDE pixels wide or high, without its EXIF data
    function shrink(file) {
        return new Promise((resolve, reject) => {
            const url = URL.createObjectURL(file);
            const img = new Image();
            img.onload = () => {
                const k = Math.min(1, MAX_SIDE / Math.max(img.naturalWidth, img.naturalHeight));
                const canvas = document.createElement("canvas");
                canvas.width = Math.round(img.naturalWidth * k);
                canvas.height = Math.round(img.naturalHeight * k);
                canvas.getContext("2d").drawImage(img, 0, 0, canvas.width, canvas.height);
                URL.revokeObjectURL(url);
                // PNG stays PNG, so screenshots keep sharp text
                const type = file.type === "image/png" ? "image/png" : "image/jpeg";
                const name = file.name.replace(/\.[^.]+$/, "") + (type === "image/png" ? ".png" : ".jpg");
                canvas.toBlob((blob) => blob ? resolve(new File([blob], name, {type})) : reject(new Error(file.name)),
                    type, 0.85);
            };
            img.onerror = () => {
                URL.revokeObjectURL(url);
                reject(new Error(file.name));
            };
            img.src = url;
        });
    }

    // the files ready to send, or an error with the message to show
    async function prepareFiles() {
        const chosen = Array.from(files.files);
        if (chosen.length > MAX_FILES) throw new Error("Please choose at most 3 files.");
        const ready = [];
        for (const file of chosen) {
            if (IMAGE.test(file.type)) {
                try {
                    ready.push(await shrink(file));
                } catch {
                    throw new Error(`The picture ${file.name} can't be opened. Save it as JPEG or PNG and try again.`);
                }
            } else if (OTHER.test(file.name)) {
                ready.push(file);
            } else {
                throw new Error(`${file.name} can't be attached. Use a picture, a PDF or a text file.`);
            }
        }
        const total = ready.reduce((n, file) => n + file.size, 0);
        if (total > MAX_BYTES) throw new Error(`The attachments are too large together (${sizeText(total)}). The limit is 8 MB.`);
        return ready;
    }

    // "PinList 2.8.0 on Android" from the address the app opened
    function deviceFromAddress() {
        const q = new URLSearchParams(location.search);
        const version = (q.get("v") || "").slice(0, 20);
        const os = (q.get("os") || "").slice(0, 120);
        if (!version && !os) return "";
        return `PinList ${version || "(version unknown)"}${os ? ` on ${os}` : ""}`;
    }

    // title, body and issue label built from the form
    function compose() {
        const k = KINDS[f.kind.value] || KINDS.other;
        const lines = [f.body.value.trim() || "(No details given)"];
        const device = f.device.value.trim();
        if (device) lines.push("", "---", `Device: ${device}`);
        return {title: `${k.prefix}: ${f.title.value.trim()}`, body: lines.join("\n"), label: k.label};
    }

    function openIssue(m) {
        const q = new URLSearchParams({title: m.title, body: m.body});
        if (m.label) q.set("labels", m.label);
        window.open(`${REPO}/issues/new?${q}`, "_blank", "noopener");
    }

    // the fields FormSubmit gets, with or without attachments
    function emailFields(m) {
        return {
            _subject: `PinList: ${m.title}`,
            _template: "box",
            _honey: f._honey.value,
            email: f.email.value.trim() || undefined, // FormSubmit uses it as Reply-To
            type: f.kind.value,
            summary: f.title.value.trim(),
            message: m.body,
        };
    }

    // An ordinary form post carries the fields and the prepared files. The files go in through DataTransfer,
    // because a file input can't be given a File any other way. FormSubmit sends the browser back afterwards.
    function postWithFiles(m, ready) {
        const post = document.createElement("form");
        post.method = "POST";
        post.action = FORM;
        post.enctype = "multipart/form-data";
        post.hidden = true;
        const back = new URL(location.href);
        back.searchParams.set("sent", "1"); // keeps v and os, so "Send more feedback" still knows the device
        back.hash = "";
        const fields = {...emailFields(m), _next: back.href, _captcha: "false"};
        for (const [name, value] of Object.entries(fields)) {
            if (value === undefined) continue;
            const input = document.createElement("input");
            input.type = "hidden";
            input.name = name;
            input.value = value;
            post.appendChild(input);
        }
        ready.forEach((file, n) => {
            const dt = new DataTransfer();
            dt.items.add(file);
            const input = document.createElement("input");
            input.type = "file";
            input.name = `attachment${n + 1}`;
            input.files = dt.files;
            post.appendChild(input);
        });
        document.body.appendChild(post);
        post.submit();
    }

    async function sendEmail(m) {
        const res = await fetch(ENDPOINT, {
            method: "POST",
            headers: {"Content-Type": "application/json", Accept: "application/json"},
            body: JSON.stringify(emailFields(m)),
        });
        const data = await res.json().catch(() => ({}));
        if (!res.ok || String(data.success) !== "true") throw new Error(data.message || res.statusText);
    }

    function done(text) {
        form.hidden = true;
        document.getElementById("thanksText").textContent = text;
        thanks.hidden = false;
        thanks.focus();
    }

    // back from FormSubmit after a message with attachments
    const query = new URLSearchParams(location.search);
    const sent = query.get("sent") === "1";
    query.delete("sent");
    const search = query.toString();

    f.device.value = deviceFromAddress();
    document.getElementById("again").href = `feedback${search ? `?${search}` : ""}`; // keeps the device filled in
    f.via.forEach((r) => r.addEventListener("change", showVia));
    files.addEventListener("change", listFiles);
    showVia();
    if (sent) done("Your feedback was sent.");

    form.addEventListener("submit", async (e) => {
        e.preventDefault();
        if (!f.title.value.trim()) {
            setStatus("Please write a one line summary.", true);
            f.title.focus();
            return;
        }
        if (via() === "email" && f.email.value.trim() && !f.email.checkValidity()) {
            setStatus("That email address doesn't look right. Fix it or leave it empty.", true);
            f.email.focus();
            return;
        }
        const m = compose();
        if (via() === "github") {
            openIssue(m);
            done("Finish the issue on GitHub, in the tab that just opened.");
            return;
        }
        send.disabled = true;
        let ready;
        try {
            if (files.files.length) setStatus("Preparing the attachments");
            ready = await prepareFiles();
        } catch (err) {
            send.disabled = false;
            setStatus(err.message, true);
            files.focus();
            return;
        }
        setStatus("Sending");
        if (ready.length) {
            postWithFiles(m, ready); // the page goes to FormSubmit and comes back with &sent=1
            return;
        }
        try {
            await sendEmail(m);
            done("Your feedback was sent.");
        } catch (err) {
            send.disabled = false;
            setStatus(`Couldn't send it (${err.message || "network error"}). ` +
                "Please try again, or choose GitHub issue above.", true);
        }
    });
})();
