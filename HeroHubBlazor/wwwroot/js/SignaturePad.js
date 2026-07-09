
    window.signaturePads = { };

    window.initSignaturePad = (canvasElement) => {
        const signaturePad = new SignaturePad(canvasElement, {
        backgroundColor: 'rgb(255, 255, 255)'
        });
    window.signaturePads[canvasElement.id] = signaturePad;
    };

    window.getSignatureDataUrl = (canvasElement) => {
        const signaturePad = window.signaturePads[canvasElement.id];
    if (signaturePad && !signaturePad.isEmpty()) {
            return signaturePad.toDataURL();
        }
    return 'data:image/png;base64,iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwAB/9sW+LAAAAAASUVORK5CYII='; // Return a transparent pixel
    };

    window.clearSignaturePad = (canvasElement) => {
        const signaturePad = window.signaturePads[canvasElement.id];
        if (signaturePad) {
            signaturePad.clear();
        }
    };

    window.destroySignaturePad = (canvasElement) => {
        if (window.signaturePads[canvasElement.id]) {
            delete window.signaturePads[canvasElement.id];
        }
    };
