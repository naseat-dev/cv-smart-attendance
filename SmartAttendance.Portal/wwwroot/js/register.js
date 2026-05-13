window.faceRegister = (function () {

    let video = null;
    let canvas = null;
    let ctx = null;
    let stream = null;
    let isStarted = false;

    // Registration uses manual single-frame capture only
    async function start() {
        if (isStarted) {
            return;
        }

        video = document.getElementById("video");
        canvas = document.getElementById("canvas");

        if (!video || !canvas) {
            console.error("Video or canvas element not found.");
            alert("Camera elements missing on the page.");
            return;
        }

        ctx = canvas.getContext("2d");

        try {
            stream = await navigator.mediaDevices.getUserMedia({
                video: {
                    width: { ideal: 640 },
                    height: { ideal: 480 },
                    facingMode: "user"
                },
                audio: false
            });

            video.srcObject = stream;
            await video.play();

            isStarted = true;
        } catch (err) {
            console.error("Camera start failed:", err);
            alert("Cannot access camera: " + (err?.message || err));
            cleanup();
        }
    }

    function stop() {
        cleanup();
    }

    function cleanup() {
        if (stream) {
            try {
                stream.getTracks().forEach(t => t.stop());
            } catch (e) {
                console.warn("Error stopping stream tracks:", e);
            }
            stream = null;
        }

        if (video) {
            try {
                video.pause();
                video.srcObject = null;
            } catch (e) {
                console.warn("Error cleaning video element:", e);
            }
        }

        isStarted = false;
    }

    function captureSingleFrame() {
        if (!video || !canvas || !ctx) return null;
        if (!isStarted || video.readyState < 2) return null;

        const w = video.videoWidth;
        const h = video.videoHeight;
        if (!w || !h) return null;

        canvas.width = w;
        canvas.height = h;

        ctx.drawImage(video, 0, 0, w, h);

        return canvas.toDataURL("image/jpeg", 0.9);
    }

    window.addEventListener("beforeunload", () => {
        cleanup();
    });

    return { start, stop, captureSingleFrame };

})();
