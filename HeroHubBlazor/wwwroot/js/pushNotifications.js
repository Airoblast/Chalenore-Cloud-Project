(function () {
    // Note: Replace with your own key pair before deploying
    //const applicationServerPublicKey = 'BLQHKrHib0guZqoAMqn1v55xL2wAD9GJABFaXzsHum9weDenMHgEsGbZb_CAy17Dj2JEOtwL9RHIhiMW1d6HoT0';
    const applicationServerPublicKey = 'BEsbVZq1zXPVKmtyMRVCemU3UtWTPgVoPc0XvW3JUzAjOeilOJpJdW4iF-5FepYjXO_Js952YE9ypjHLz3Ju0fM';
    const privateKey = 'LYkbq4bAcVQE3cvAFvrDMogsXC5eI0GjgVUoGtzRiRM';
   

    window.blazorPushNotifications = {
        requestSubscription: async () => {
            const worker = await navigator.serviceWorker.getRegistration();
            const existingSubscription = await worker.pushManager.getSubscription();
            if (!existingSubscription) {
                const newSubscription = await subscribe(worker);
                if (newSubscription) {
                    return {
                        url: newSubscription.endpoint,
                        p256dh: arrayBufferToBase64(newSubscription.getKey('p256dh')),
                        auth: arrayBufferToBase64(newSubscription.getKey('auth'))
                    };
                }
            }
        }
    };

    async function subscribe(worker) {
        try {
            return await worker.pushManager.subscribe({
                userVisibleOnly: true,
                applicationServerKey: applicationServerPublicKey
            });
        } catch (error) {
            if (error.name === 'NotAllowedError') {
                return null;
            }
            throw error;
        }
    }

    function arrayBufferToBase64(buffer) {
        // https://stackoverflow.com/a/9458996
        var binary = '';
        var bytes = new Uint8Array(buffer);
        var len = bytes.byteLength;
        for (var i = 0; i < len; i++) {
            binary += String.fromCharCode(bytes[i]);
        }
        return window.btoa(binary);
    }
})();
