window.captureImageAndReturnBase64 = async function () {
    // SVG for Flip Camera (Figma)
    const flipSvg = `<svg width="24" height="22" viewBox="0 0 24 22" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M17.5571 2.44434H21.1655C21.7956 2.44434 22.3356 2.68406 22.7847 3.16309C23.2337 3.64215 23.4582 4.21736 23.4575 4.88867V19.5557C23.4575 20.2278 23.233 20.8032 22.7847 21.2822C22.3363 21.7613 21.7964 22.0008 21.1655 22H2.83447C2.20432 22 1.66467 21.7605 1.21631 21.2822C0.768131 20.804 0.543269 20.2285 0.54248 19.5557V4.88867C0.542529 4.21658 0.767274 3.64132 1.21631 3.16309C1.66544 2.68479 2.20508 2.44515 2.83447 2.44434H6.44287L8.56299 0H15.437L17.5571 2.44434ZM7.47412 4.88867H2.83447V19.5557H21.1655V4.88867H16.5259L14.4351 2.44434H9.56494L7.47412 4.88867ZM19.7339 12.2227L18.5308 13.5059L17.6714 12.6504C17.5758 14.2586 16.9843 15.6081 15.896 16.6982C14.8076 17.7884 13.5089 18.3329 12.0005 18.333C11.5239 18.333 11.0609 18.2617 10.6118 18.1191C10.1628 17.9766 9.72808 17.7834 9.30811 17.5391L10.5679 16.1943C10.7962 16.297 11.03 16.3733 11.269 16.4238C11.5081 16.4743 11.7522 16.5 12.0005 16.5C13.0314 16.5007 13.919 16.1393 14.6636 15.416C15.4083 14.6925 15.8381 13.7906 15.9526 12.7109L15.2085 13.5059L14.0054 12.2227L16.8696 9.16699L19.7339 12.2227ZM12.0005 6.11133C12.4785 6.11137 12.9419 6.18264 13.3901 6.3252C13.8384 6.46778 14.2729 6.66088 14.6929 6.90527L13.4321 8.25C13.2038 8.14899 12.97 8.07281 12.731 8.02148C12.492 7.97019 12.2486 7.94436 12.0005 7.94434C10.9695 7.94515 10.0811 8.30676 9.33643 9.0293C8.5917 9.75204 8.16194 10.6538 8.04736 11.7334L8.79248 10.9385L9.99463 12.2227L7.13037 15.2773L4.26611 12.2227L5.46924 10.9385L6.32861 11.7949C6.42409 10.1865 7.01653 8.83632 8.10498 7.74609C9.19335 6.65611 10.4921 6.11133 12.0005 6.11133Z" fill="black" fill-opacity="0.64"/></svg>`;

    return new Promise(async (resolve) => {
        // Modal overlay: NO SCROLLBAR, NO OVERFLOW
        let modal = document.createElement('div');
        modal.style.position = 'fixed';
        modal.style.inset = '0';
        modal.style.zIndex = '9999';
        modal.style.display = 'flex';
        modal.style.alignItems = 'center';
        modal.style.justifyContent = 'center';
        modal.style.background = 'rgba(94, 119, 145, 0.18)';
        modal.style.width = '100vw';
        modal.style.height = '100vh';
        modal.style.overflow = 'hidden'; // <-- Key for NO SCROLL

        // Camera container: max out available space, but never overflow viewport!
        let camWrap = document.createElement('div');
        camWrap.style.position = 'relative';
        camWrap.style.width = 'min(650px, 98vw)';
        camWrap.style.height = 'min(90vh, 880px)';
        camWrap.style.background = 'rgba(94, 119, 145, 0.18)';
        camWrap.style.borderRadius = '2px';
        camWrap.style.outline = '1px solid rgba(94, 119, 145, 0.18)';
        camWrap.style.overflow = 'hidden';
        camWrap.style.display = 'flex';
        camWrap.style.flexDirection = 'column';
        camWrap.style.justifyContent = 'flex-start';
        camWrap.style.alignItems = 'center';
        camWrap.style.maxWidth = '98vw';
        camWrap.style.maxHeight = '98vh';
        camWrap.style.boxSizing = 'border-box';

        // Camera view (fills frame, maintains aspect ratio)
        let video = document.createElement('video');
        video.autoplay = true;
        video.playsInline = true;
        video.style.width = '100%';
        video.style.height = '100%';
        video.style.objectFit = 'cover'; // Use cover for natural camera view
        video.style.background = '#222';
        video.style.display = 'block';

        // Preview image
        let imgPreview = document.createElement('img');
        imgPreview.style.width = '100%';
        imgPreview.style.height = '100%';
        imgPreview.style.objectFit = 'cover';
        imgPreview.style.position = 'absolute';
        imgPreview.style.top = '0';
        imgPreview.style.left = '0';
        imgPreview.style.display = 'none';

        camWrap.appendChild(video);
        camWrap.appendChild(imgPreview);

        // Flip Camera Button
        let flipBtnWrap = document.createElement('div');
        flipBtnWrap.style.position = 'absolute';
        flipBtnWrap.style.right = '28px'; // Use right, not left+calc
        flipBtnWrap.style.top = '25px';
        flipBtnWrap.style.display = 'none';
        flipBtnWrap.style.justifyContent = 'center';
        flipBtnWrap.style.alignItems = 'center';

        let flipBtn = document.createElement('button');
        flipBtn.style.width = '42px';
        flipBtn.style.height = '42px';
        flipBtn.style.background = 'white';
        flipBtn.style.border = 'none';
        flipBtn.style.borderRadius = '4px';
        flipBtn.style.display = 'flex';
        flipBtn.style.justifyContent = 'center';
        flipBtn.style.alignItems = 'center';
        flipBtn.style.cursor = 'pointer';
        flipBtn.title = 'Switch camera';
        flipBtn.innerHTML = flipSvg;
        flipBtnWrap.appendChild(flipBtn);

        camWrap.appendChild(flipBtnWrap);

        // Close Button
        let closeBtnWrap = document.createElement('div');
        closeBtnWrap.style.position = 'absolute';
        closeBtnWrap.style.left = '25px';
        closeBtnWrap.style.top = '25px';
        closeBtnWrap.style.display = 'inline-flex';
        closeBtnWrap.style.justifyContent = 'center';
        closeBtnWrap.style.alignItems = 'center';

        let closeBtn = document.createElement('button');
        closeBtn.style.width = '42px';
        closeBtn.style.height = '41px';
        closeBtn.style.background = 'white';
        closeBtn.style.border = 'none';
        closeBtn.style.borderRadius = '4px';
        closeBtn.style.display = 'flex';
        closeBtn.style.justifyContent = 'center';
        closeBtn.style.alignItems = 'center';
        closeBtn.style.cursor = 'pointer';
        closeBtn.style.fontSize = '24px';
        closeBtn.style.fontWeight = 'bold';
        closeBtn.style.color = '#607B96';
        closeBtn.innerHTML = '✕';
        closeBtn.title = 'Close';
        closeBtnWrap.appendChild(closeBtn);

        camWrap.appendChild(closeBtnWrap);

        // CAPTURE BUTTON BAR
        let btnBar = document.createElement('div');
        btnBar.style.position = 'absolute';
        btnBar.style.left = '50%';
        btnBar.style.bottom = '32px';
        btnBar.style.transform = 'translateX(-50%)';
        btnBar.style.display = 'inline-flex';
        btnBar.style.justifyContent = 'center';
        btnBar.style.alignItems = 'center';
        btnBar.style.zIndex = '2';

        let captureBtn = document.createElement('button');
        captureBtn.type = 'button';
        captureBtn.style.height = '48px';
        captureBtn.style.minWidth = '130px';
        captureBtn.style.paddingLeft = '20px';
        captureBtn.style.paddingRight = '20px';
        captureBtn.style.background = '#52824A';
        captureBtn.style.border = 'none';
        captureBtn.style.borderRadius = '4px';
        captureBtn.style.justifyContent = 'center';
        captureBtn.style.alignItems = 'center';
        captureBtn.style.gap = '8px';
        captureBtn.style.display = 'flex';
        captureBtn.style.cursor = 'pointer';
        captureBtn.style.fontFamily = "'Nunito Sans', sans-serif";
        captureBtn.style.fontWeight = '700';
        captureBtn.style.fontSize = '16px';
        captureBtn.style.color = 'white';
        captureBtn.innerHTML = `<span style="display:inline-flex;align-items:center;gap:7px;">
<svg width="15" height="16" viewBox="0 0 15 16" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M7.66699 0.666992C7.92879 0.666992 8.18767 0.680273 8.44238 0.707031C8.47268 0.70831 8.50303 0.71228 8.5332 0.717773C11.1496 1.02568 13.3444 2.71055 14.373 5.02832C14.386 5.05339 14.3975 5.07965 14.4072 5.10645C14.7888 5.99421 15 6.9724 15 8C15 9.60887 14.482 11.0966 13.6035 12.3057C13.5826 12.3403 13.5586 12.3737 13.5312 12.4043C12.1932 14.1831 10.0643 15.333 7.66699 15.333C7.40543 15.333 7.14707 15.3197 6.89258 15.293C6.86209 15.2917 6.83114 15.2878 6.80078 15.2822C4.18471 14.9744 1.98971 13.29 0.960938 10.9727C0.947668 10.947 0.936659 10.92 0.926758 10.8926C0.545364 10.005 0.333984 9.02728 0.333984 8C0.333986 6.39113 0.852004 4.90344 1.73047 3.69434C1.75143 3.65972 1.77537 3.62635 1.80273 3.5957C3.14083 1.81688 5.26966 0.666992 7.66699 0.666992ZM8.05957 13.9873C9.72605 13.8797 11.2076 13.0919 12.2285 11.8984L10.7471 9.33301L8.05957 13.9873ZM2.67773 11.333C3.56025 12.6514 4.95122 13.6013 6.57031 13.9004L8.05273 11.333H2.67773ZM10.3613 6L11.3154 7.65137C11.3215 7.66123 11.3275 7.67151 11.333 7.68164L13.0498 10.6543C13.4451 9.85411 13.667 8.95292 13.667 8C13.667 7.29873 13.5463 6.62555 13.3252 6H10.3613ZM2.28418 5.3457C1.88885 6.14589 1.66699 7.04708 1.66699 8C1.66699 8.70127 1.78769 9.37444 2.00879 10H4.97266L4.01758 8.34668C4.01253 8.33836 4.0076 8.3298 4.00293 8.32129L2.28418 5.3457ZM6.51172 6L5.35645 8L6.51172 10H8.82227L9.97754 8L8.82227 6H6.51172ZM7.27441 2.0127C5.60792 2.12033 4.12642 2.90812 3.10547 4.10156L4.58691 6.66699L5.54395 5.01074C5.54761 5.00414 5.55081 4.9967 5.55469 4.99023L7.27441 2.0127ZM7.28223 4.66699H12.6562C11.7737 3.3486 10.3827 2.39871 8.76367 2.09961L7.28223 4.66699Z" fill="white"/>
</svg>
<span>Capture</span>
</span>`;

        btnBar.appendChild(captureBtn);
        camWrap.appendChild(btnBar);

        // PREVIEW BUTTONS BAR (always at bottom, never out of view)
        let previewBtnBar = document.createElement('div');
        previewBtnBar.style.position = 'absolute';
        previewBtnBar.style.left = '50%';
        previewBtnBar.style.bottom = '32px';
        previewBtnBar.style.transform = 'translateX(-50%)';
        previewBtnBar.style.padding = '4px 4px';
        previewBtnBar.style.background = 'white';
        previewBtnBar.style.borderRadius = '4px';
        previewBtnBar.style.display = 'flex';
        previewBtnBar.style.gap = '24px';
        previewBtnBar.style.justifyContent = 'center';
        previewBtnBar.style.alignItems = 'center';
        previewBtnBar.style.boxShadow = '0 2px 6px 0 rgba(0,0,0,0.06)';
        previewBtnBar.style.visibility = 'hidden';
        previewBtnBar.style.zIndex = '2';

        // Retake Button
        let retakeBtn = document.createElement('button');
        retakeBtn.type = 'button';
        retakeBtn.style.height = '48px';
        retakeBtn.style.minWidth = '112px';
        retakeBtn.style.padding = '0 20px';
        retakeBtn.style.background = 'rgba(217, 45, 32, 0.09)';
        retakeBtn.style.border = '1px solid #D92D20';
        retakeBtn.style.borderRadius = '4px';
        retakeBtn.style.display = 'flex';
        retakeBtn.style.alignItems = 'center';
        retakeBtn.style.justifyContent = 'center';
        retakeBtn.style.cursor = 'pointer';
        retakeBtn.innerHTML = `<span style="color:#B42318;font-family:'Nunito Sans',sans-serif;font-weight:700;font-size:16px;line-height:24px;">Retake</span>`;

        // Save Button (with SVG)
        let saveBtn = document.createElement('button');
        saveBtn.type = 'button';
        saveBtn.style.height = '48px';
        saveBtn.style.minWidth = '112px';
        saveBtn.style.padding = '0 20px';
        saveBtn.style.background = '#52824A';
        saveBtn.style.border = 'none';
        saveBtn.style.borderRadius = '4px';
        saveBtn.style.display = 'flex';
        saveBtn.style.alignItems = 'center';
        saveBtn.style.justifyContent = 'center';
        saveBtn.style.cursor = 'pointer';
        saveBtn.innerHTML = `<span style="display:flex;align-items:center;">
        <svg width="12" height="10" style="margin-right:8px;" viewBox="0 0 12 10" fill="none" xmlns="http://www.w3.org/2000/svg"><path d="M10.8623 0.86201C11.1226 0.60204 11.5444 0.601932 11.8046 0.86201C12.065 1.12236 12.065 1.54502 11.8046 1.80537L4.47163 9.13838C4.21128 9.39873 3.78862 9.39873 3.52827 9.13838L0.195262 5.80537C-0.0650874 5.54502 -0.0650874 5.12236 0.195262 4.86201C0.455516 4.60193 0.877324 4.60204 1.13765 4.86201L3.99995 7.72432L10.8623 0.86201Z" fill="white"/></svg>
        <span style="color:white;font-family:'Nunito Sans',sans-serif;font-weight:700;font-size:16px;line-height:24px;">Save</span>
    </span>`;

        previewBtnBar.appendChild(retakeBtn);
        previewBtnBar.appendChild(saveBtn);
        camWrap.appendChild(previewBtnBar);

        modal.appendChild(camWrap);
        document.body.appendChild(modal);

        // Camera logic
        let stream = null;
        let currentDeviceId = null;
        let devices = [];
        let facingMode = 'environment';

        // Show/hide flip camera button
        async function setFlipBtnVisibility() {
            await enumerateCameras();
            flipBtnWrap.style.display = (devices.length > 1) ? 'inline-flex' : 'none';
        }

        async function startCamera(facing = 'environment', deviceId = null) {
            if (stream) stream.getTracks().forEach(track => track.stop());
            let constraints = {};
            if (deviceId) {
                constraints = { video: { deviceId: { exact: deviceId }, width: { ideal: 1280 }, height: { ideal: 720 } } };
            } else {
                constraints = { video: { facingMode: { ideal: facing }, width: { ideal: 1280 }, height: { ideal: 720 } } };
            }
            try {
                stream = await navigator.mediaDevices.getUserMedia(constraints);
                video.srcObject = stream;
                video.play();
            } catch (err) {
                showCameraError(err);
                return false;
            }
            return true;
        }

        async function enumerateCameras() {
            const allDevices = await navigator.mediaDevices.enumerateDevices();
            devices = allDevices.filter(d => d.kind === 'videoinput');
            return devices;
        }

        function showCameraError(err) {
            video.style.display = 'none';
            imgPreview.style.display = 'none';
            btnBar.style.display = 'none';
            previewBtnBar.style.display = 'none';
            flipBtnWrap.style.display = 'none';
            let errDiv = document.createElement('div');
            errDiv.style.position = 'absolute';
            errDiv.style.left = '50%';
            errDiv.style.top = '50%';
            errDiv.style.transform = 'translate(-50%,-50%)';
            errDiv.style.color = '#B42318';
            errDiv.style.fontFamily = "'Nunito Sans',sans-serif";
            errDiv.style.fontWeight = '700';
            errDiv.style.fontSize = '18px';
            errDiv.innerText =
                err && err.name === 'NotAllowedError'
                    ? 'Camera access denied. Please allow camera permissions in your browser.'
                    : (err && err.name === 'NotReadableError')
                        ? 'Camera is in use by another application or tab.'
                        : 'Camera not available or not supported.';
            camWrap.appendChild(errDiv);
        }

        // ---- Setup camera on load
        await setFlipBtnVisibility();
        let started = await startCamera(facingMode);
        if (started) await setFlipBtnVisibility();

        // Flip camera logic
        flipBtn.onclick = async function () {
            await enumerateCameras();
            if (devices.length > 1) {
                let curId = stream.getVideoTracks()[0].getSettings().deviceId;
                let idx = devices.findIndex(d => d.deviceId === curId);
                let nextIdx = (idx + 1) % devices.length;
                currentDeviceId = devices[nextIdx].deviceId;
                await startCamera(null, currentDeviceId);
                await setFlipBtnVisibility();
            }
        };

        // Capture logic
        let lastBase64 = null;
        captureBtn.onclick = function () {
            let canvas = document.createElement('canvas');
            canvas.width = video.videoWidth;
            canvas.height = video.videoHeight;
            canvas.getContext('2d').drawImage(video, 0, 0, canvas.width, canvas.height);
            let dataUrl = canvas.toDataURL('image/png');
            lastBase64 = dataUrl.split(',')[1];

            video.style.display = 'none';
            imgPreview.style.display = '';
            imgPreview.src = dataUrl;

            btnBar.style.visibility = 'hidden';
            previewBtnBar.style.visibility = 'visible';

            video.pause();
            stream.getTracks().forEach(track => track.enabled = false);
        };

        // Retake
        retakeBtn.onclick = function () {
            imgPreview.style.display = 'none';
            video.style.display = 'block';
            btnBar.style.visibility = 'visible';
            previewBtnBar.style.visibility = 'hidden';
            stream.getTracks().forEach(track => track.enabled = true);
            video.play();
            lastBase64 = null;
        };

        // Save (Accept)
        saveBtn.onclick = function () {
            if (stream) stream.getTracks().forEach(track => track.stop());
            document.body.removeChild(modal);
            resolve(lastBase64);
        };

        // Close
        closeBtn.onclick = function () {
            if (stream) stream.getTracks().forEach(track => track.stop());
            document.body.removeChild(modal);
            resolve(null);
        };
    });
};

/*
 * Camera helper functions
 */
window.cameraHelper = {

    /**
     * Returns a list of available video input devices (cameras).
     */
    getVideoInputDevices: async function () {
        if (!navigator.mediaDevices || !navigator.mediaDevices.enumerateDevices) {
            return [];
        }
        const devices = await navigator.mediaDevices.enumerateDevices();
        return devices
            .filter(device => device.kind === "videoinput")
            .map(device => ({
                deviceId: device.deviceId,
                label: device.label || `Camera ${Math.random().toString(36).substr(2, 5)}`
            }));
    }
}

/**
 * Helper object for ZXing camera library.
 */
window.zxingHelper = {

    /**
     * Switches the camera source to the next available option in the camera source <select> element.
     * If only one camera is available, does nothing.
     * Triggers the onchange event handler if present.
     */
    switchToNextCamera: function () {
        const sourceSelect = document.querySelector('select[data-action="sourceSelect"]');
        if (!sourceSelect || sourceSelect.options.length <= 1) return;

        // Move to next index, wrap to 0 if at the end
        sourceSelect.selectedIndex = (sourceSelect.selectedIndex + 1) % sourceSelect.options.length;

        // Call the library's existing onchange logic
        if (typeof sourceSelect.onchange === "function") {
            sourceSelect.onchange();
        }
    }
};
