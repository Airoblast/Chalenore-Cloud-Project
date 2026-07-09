window.blazorSignature = {
    handlers: {},

    init: function (canvasId) {
        var canvas = document.getElementById(canvasId);
        if (!canvas) return;

        var ctx = canvas.getContext('2d');
        var drawing = false;

        // Resize canvas to fit its container
        var resize = function () {
            if (!canvas || !canvas.parentElement) return;
            var rect = canvas.parentElement.getBoundingClientRect();
            canvas.width = rect.width;
            canvas.height = rect.height;
        };

        window.addEventListener('resize', resize);
        resize();

        // Set up drawing styles
        ctx.lineWidth = 2;
        ctx.lineCap = 'round';
        ctx.strokeStyle = '#000000';

        var getPos = function (e) {
            var rect = canvas.getBoundingClientRect();
            var clientX = e.touches ? e.touches[0].clientX : e.clientX;
            var clientY = e.touches ? e.touches[0].clientY : e.clientY;
            return { x: clientX - rect.left, y: clientY - rect.top };
        };

        var start = function (e) {
            e.preventDefault();
            drawing = true;
            var pos = getPos(e);
            ctx.beginPath();
            ctx.moveTo(pos.x, pos.y);
        };

        var draw = function (e) {
            if (!drawing) return;
            e.preventDefault();
            var pos = getPos(e);
            ctx.lineTo(pos.x, pos.y);
            ctx.stroke();
        };

        var stop = function () { drawing = false; };

        // Mouse events
        canvas.addEventListener('mousedown', start);
        canvas.addEventListener('mousemove', draw);
        window.addEventListener('mouseup', stop);

        // Touch events
        canvas.addEventListener('touchstart', start);
        canvas.addEventListener('touchmove', draw);
        window.addEventListener('touchend', stop);

        // Store handlers for cleanup
        this.handlers[canvasId] = {
            resize: resize,
            stop: stop
        };
    },

    destroy: function (canvasId) {
        var handler = this.handlers[canvasId];
        if (handler) {
            window.removeEventListener('resize', handler.resize);
            window.removeEventListener('mouseup', handler.stop);
            window.removeEventListener('touchend', handler.stop);
            delete this.handlers[canvasId];
        }
    },

    clear: function (canvasId) {
        var canvas = document.getElementById(canvasId);
        if (canvas) {
            var ctx = canvas.getContext('2d');
            ctx.clearRect(0, 0, canvas.width, canvas.height);
        }
    },

    get: function (canvasId) {
        var canvas = document.getElementById(canvasId);
        return canvas ? canvas.toDataURL('image/png') : null;
    }
};