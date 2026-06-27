export function attachCropper(stage, dotNetReference) {
    if (!stage || stage.dataset.cropperAttached === "true") {
        return;
    }

    stage.dataset.cropperAttached = "true";

    let interaction = null;
    let grabOffsetX = 0;
    let grabOffsetY = 0;
    let startPointerX = 0;
    let startPointerY = 0;
    let startLeft = 0;
    let startTop = 0;
    let startWidth = 0;
    let startHeight = 0;

    const box = stage.querySelector(".crop-box");

    const moveTo = (clientX, clientY) => {
        const stageRect = stage.getBoundingClientRect();
        const boxRect = box.getBoundingClientRect();

        const maxLeft = stageRect.width - boxRect.width;
        const maxTop = stageRect.height - boxRect.height;
        const left = clamp(clientX - stageRect.left - grabOffsetX, 0, maxLeft);
        const top = clamp(clientY - stageRect.top - grabOffsetY, 0, maxTop);

        dotNetReference.invokeMethodAsync(
            "UpdateCropPosition",
            stageRect.width === 0 ? 0 : left / stageRect.width,
            stageRect.height === 0 ? 0 : top / stageRect.height);
    };

    const resizeTo = (clientX, clientY) => {
        const stageRect = stage.getBoundingClientRect();
        const aspect = 35 / 45;
        const minHeight = Math.min(stageRect.height, Math.max(36, stageRect.height * 0.08));
        const minWidth = minHeight * aspect;
        const deltaX = clientX - startPointerX;
        const deltaY = clientY - startPointerY;

        let left = startLeft;
        let top = startTop;
        let width = startWidth;
        let height = startHeight;

        if (interaction === "bottom-right") {
            height = Math.max(minHeight, startHeight + Math.max(deltaY, deltaX / aspect));
            width = height * aspect;
        } else if (interaction === "bottom-left") {
            height = Math.max(minHeight, startHeight + Math.max(deltaY, -deltaX / aspect));
            width = height * aspect;
            left = startLeft + startWidth - width;
        } else if (interaction === "top-right") {
            height = Math.max(minHeight, startHeight + Math.max(-deltaY, deltaX / aspect));
            width = height * aspect;
            top = startTop + startHeight - height;
        } else if (interaction === "top-left") {
            height = Math.max(minHeight, startHeight + Math.max(-deltaY, -deltaX / aspect));
            width = height * aspect;
            left = startLeft + startWidth - width;
            top = startTop + startHeight - height;
        }

        if (left < 0) {
            width += left;
            height = width / aspect;
            left = 0;
        }

        if (top < 0) {
            height += top;
            width = height * aspect;
            top = 0;
        }

        if (left + width > stageRect.width) {
            width = stageRect.width - left;
            height = width / aspect;
        }

        if (top + height > stageRect.height) {
            height = stageRect.height - top;
            width = height * aspect;
        }

        if (width < minWidth || height < minHeight) {
            width = minWidth;
            height = minHeight;
        }

        dotNetReference.invokeMethodAsync(
            "UpdateCrop",
            stageRect.width === 0 ? 0 : left / stageRect.width,
            stageRect.height === 0 ? 0 : top / stageRect.height,
            stageRect.width === 0 ? 0 : width / stageRect.width,
            stageRect.height === 0 ? 0 : height / stageRect.height);
    };

    box.addEventListener("pointerdown", event => {
        event.preventDefault();
        interaction = event.target.dataset.handle ?? "move";
        const boxRect = box.getBoundingClientRect();
        const stageRect = stage.getBoundingClientRect();
        grabOffsetX = event.clientX - boxRect.left;
        grabOffsetY = event.clientY - boxRect.top;
        startPointerX = event.clientX;
        startPointerY = event.clientY;
        startLeft = boxRect.left - stageRect.left;
        startTop = boxRect.top - stageRect.top;
        startWidth = boxRect.width;
        startHeight = boxRect.height;
        box.setPointerCapture(event.pointerId);
    });

    box.addEventListener("pointermove", event => {
        if (!interaction) {
            return;
        }

        event.preventDefault();
        if (interaction === "move") {
            moveTo(event.clientX, event.clientY);
        } else {
            resizeTo(event.clientX, event.clientY);
        }
    });

    box.addEventListener("pointerup", event => {
        interaction = null;
        box.releasePointerCapture(event.pointerId);
    });

    box.addEventListener("pointercancel", () => {
        interaction = null;
    });
}

export function triggerFileDownload(url) {
    const link = document.createElement("a");
    link.href = url;
    link.download = "";
    document.body.appendChild(link);
    link.click();
    link.remove();
}

export async function uploadSelectedPhoto(input, uploadUrl, maxBytes) {
    const file = input?.files?.[0];
    if (!file) {
        return {
            ok: false,
            status: 0,
            body: "Please choose an image file."
        };
    }

    if (file.size <= 0) {
        return {
            ok: false,
            status: 0,
            body: `The selected file is empty: ${file.name}.`
        };
    }

    if (file.size > maxBytes) {
        return {
            ok: false,
            status: 0,
            body: `Upload must be up to 12 MB. Selected file size: ${file.size} bytes.`
        };
    }

    const form = new FormData();
    form.append("file", file, file.name);

    const response = await fetch(uploadUrl, {
        method: "POST",
        body: form
    });

    return {
        ok: response.ok,
        status: response.status,
        body: await response.text()
    };
}

function clamp(value, min, max) {
    return Math.min(Math.max(value, min), max);
}
