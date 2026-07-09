window.getVideoPosition = (elementId) => {
    let player = document.getElementById(elementId);
    return player ? player.currentTime : 0;
};

window.getVideoDuration = (elementId) => {
    let player = document.getElementById(elementId);
    return player ? player.duration : 0;
};

window.setVideoPosition = (elementId, seconds) => {
    let player = document.getElementById(elementId);
    if (player) {
        if (player.readyState >= 1) {
            player.currentTime = seconds;
        } else {
            player.onloadedmetadata = () => {
                player.currentTime = seconds;
                player.onloadedmetadata = null;
            };
        }
    }
};

window.loadVideoSource = (elementId) => {
    let player = document.getElementById(elementId);
    if (player) {
        player.load();
    }
};
