// The feedback form: opens a pre-filled GitHub issue. Sending by email is built too, but off (see the TODO below).
// PinList's Settings opens this page as feedback#v=2.14.0&os=Android, which fills in the Device field. Browsers never
// send what's after the #, so nobody gets it before the form is sent. (PinList 2.13.1 and older use ? instead.)
(function () {
    "use strict";

    // TODO: turn feedback by email back on. It is off since 2.14.0, because FormSubmit, which delivered it, is gone.
    // The site has no server, so it needs such a service. The code here is written for Forminit (forminit.com), which
    // looked like a good fit in January 2027: a UK company, messages kept in Ireland, free for 250 messages a month.
    // It was only tested with a fake copy of Forminit. To turn it on:
    //   1. Create a form there, allow only the domain filipraic.github.io and set Reply-To to {{sender.email}}.
    //   2. Ask Forminit for the signed data processing agreement. Leave "AI Classify" off, it sends the text to the US.
    //   3. Put the form's id into FORM_ID (it's public, like in every form of that kind). The email parts of the page
    //      then show by themselves.
    //   4. In privacy.html, put back the three parts about email, which wait there in comments marked TODO, and change
    //      the effective date. Check first that what they say about Forminit is still true.
    //   5. Update the README and the changelog, and send a real message with an attachment.
    // The policy then promises that messages are deleted within 12 months, which has to be done by hand.
    const FORM_ID = "";
    const ENDPOINT = `https://forminit.com/f/${FORM_ID}`;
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
    // EXIF data (the GPS position too). Other files go as they are, within the type and size limits. Forminit doesn't
    // list .log among the files it takes, so a log is sent as a .txt file.
    const MAX_FILES = 3;
    const MAX_BYTES = 8 * 1024 * 1024;
    const MAX_SIDE = 1600;
    const IMAGE = /^image\/(jpeg|png|webp)$/;
    const OTHER = /\.(pdf|txt|csv|log)$/i;
    const TYPES = {pdf: "application/pdf", txt: "text/plain", csv: "text/csv", log: "text/plain"};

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

    // a PDF or text file with the type that belongs to its name (browsers give some of them another one, or none)
    function typed(file) {
        const extension = file.name.split(".").pop().toLowerCase();
        return new File([file], extension === "log" ? `${file.name}.txt` : file.name, {type: TYPES[extension]});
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
                ready.push(typed(file));
            } else {
                throw new Error(`${file.name} can't be attached. Use a picture, a PDF or a text file.`);
            }
        }
        const total = ready.reduce((n, file) => n + file.size, 0);
        if (total > MAX_BYTES) throw new Error(`The attachments are too large together (${sizeText(total)}). The limit is 8 MB.`);
        return ready;
    }

    // "PinList 2.14.0 on Android" from the address the app opened
    function deviceFromAddress() {
        const kept = new URLSearchParams(location.hash.slice(1));
        const q = kept.has("v") || kept.has("os") ? kept : new URLSearchParams(location.search);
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

    // Forminit knows each field by its name: fi-(kind of field)-(name). It answers with success: false when it refuses
    // a message, also with HTTP 200.
    async function sendEmail(m, ready) {
        const data = new FormData();
        const email = f.email.value.trim();
        if (email) data.append("fi-sender-email", email); // the address a reply goes to
        data.append("fi-text-type", f.kind.value);
        data.append("fi-text-summary", m.title);
        data.append("fi-text-message", m.body);
        ready.forEach((file) => data.append("fi-file-attachments[]", file, file.name));
        if (f._honey.value) data.append("_gotcha", f._honey.value); // filled in by a robot: goes to the spam folder
        const res = await fetch(ENDPOINT, {
            method: "POST",
            headers: {Accept: "application/json"},
            credentials: "omit",
            referrerPolicy: "origin", // only the website's address, not the page's
            body: data,
        });
        const answer = await res.json().catch(() => ({}));
        if (!res.ok || answer.success !== true) throw new Error(answer.message || res.statusText || `error ${res.status}`);
    }

    function done(text) {
        form.hidden = true;
        document.getElementById("thanksText").textContent = text;
        thanks.hidden = false;
        thanks.focus();
    }

    const device = deviceFromAddress();

    // an empty form with the device filled in
    function start() {
        form.reset();
        f.device.value = device;
        if (!FORM_ID) f.via.value = "github";
        send.disabled = false;
        listFiles();
        showVia();
        thanks.hidden = true;
        form.hidden = false;
    }

    document.querySelectorAll("[data-email]").forEach((part) => part.hidden = !FORM_ID);
    f.via.forEach((r) => r.addEventListener("change", showVia));
    files.addEventListener("change", listFiles);
    document.getElementById("again").addEventListener("click", (e) => {
        e.preventDefault();
        start();
        f.title.focus();
    });
    start();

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
        try {
            await sendEmail(m, ready);
            done("Your feedback was sent.");
        } catch (err) {
            send.disabled = false;
            setStatus(`Couldn't send it (${err.message || "network error"}). ` +
                "Please try again, or choose GitHub issue above.", true);
        }
    });
})();
