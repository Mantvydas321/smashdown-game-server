function clamp(value, min, max) {
    return Math.min(Math.max(value, min), max);
}

function checkIfIos() {
    return [
            'iPad Simulator',
            'iPhone Simulator',
            'iPod Simulator',
            'iPad',
            'iPhone',
            'iPod'
        ].includes(navigator.platform)
        // iPad on iOS 13 detection
        || (navigator.userAgent.includes("Mac") && "ontouchend" in document)
}


const ios = checkIfIos();

const connection = new signalR.HubConnectionBuilder()
    .withUrl("/signalr")
    .withAutomaticReconnect()
    .configureLogging(signalR.LogLevel.Information)
    .build();

class Application {

    state = 'loading';
    playerName = null;
    phoneNumber = null;
    gameId = null;
    sendData = false;
    lastSent = new Date();

    // HTML views elements
    loadingDiv = null;
    errorDiv = null;
    connectingDiv = null;
    registerDiv = null;

    runningDiv = null;

    // HTML elements
    errorText = null;
    consentButton = null;
    form = null;
    nameInput = null;
    canvas = null;

    // Canvas context
    ctx = null;

    load() {
        console.log('Application loading');

        this.loadingDiv = document.getElementById('loading-container');
        this.errorDiv = document.getElementById('error-container');
        this.registerDiv = document.getElementById('register-container');
        this.connectingDiv = document.getElementById('connecting-container');
        this.runningDiv = document.getElementById('running-container');

        this.consentButton = document.getElementById('consent-button');
        this.errorText = document.getElementById('error-text');
        this.form = document.getElementById('player-form');
        this.nameInput = document.getElementById('name-input');
        this.phoneNumberInput = document.getElementById('phone-input');
        this.canvas = document.getElementById('running-canvas');

        this.ctx = this.canvas.getContext('2d');

        if (!this.loadingDiv || !this.errorDiv || !this.registerDiv || !this.connectingDiv || !this.runningDiv ||
            !this.consentButton || !this.errorText || !this.form || !this.nameInput || !this.phoneNumberInput ||
            !this.canvas || !this.ctx
        ) {
            this.showError('Loading error');
            return;
        }

        let isDeviceMotionSupported = 'ondevicemotion' in window;
        if (!isDeviceMotionSupported) {
            this.showError('Device motion is not supported');
            return;
        }

        this.consentButton.addEventListener('click', (event) => this.onConsentClick(event));
        this.form.addEventListener('submit', (event) => this.onFormSubmit(event));

        console.log('Application loaded');
    }

    onConsentClick(event) {
        if ('requestPermission' in DeviceOrientationEvent) {
            console.log('Requesting permission for device motion');
            DeviceOrientationEvent
                .requestPermission()
                .then((response) => {
                    if (response === 'granted') {
                        this.onConsentGranted();
                    } else {
                        this.showError('Device motion permission denied');
                    }
                })
                .catch((error) => this.showError(error));
        } else {
            this.onConsentGranted();
        }

        if ("wakeLock" in navigator) {
            navigator.wakeLock.request("screen")
                .then(sentinel => this.wakeLockSentinel = sentinel)
                .then(() => console.log("Wake Lock acquired"))
                .catch((error) => console.error("Wake Lock error", error));
        }
    }

    onConsentGranted() {
        console.log('Device motion permission granted');
        addEventListener('devicemotion', (event) => this.onDeviceMotion(event));
    }

    showError(errorMsg) {
        console.error(errorMsg);
        this.state = 'error';
        this.errorText.textContent = errorMsg;
        this.changeView(this.errorDiv);
    }

    changeView(viewDiv) {
        console.log(`Changing view to ${viewDiv.id}`);

        if (viewDiv === this.loadingDiv) {
            this.loadingDiv.style.display = 'block';
        } else {
            this.loadingDiv.style.display = 'None';
        }

        if (viewDiv === this.errorDiv) {
            this.errorDiv.style.display = 'block';
        } else {
            this.errorDiv.style.display = 'None';
        }

        if (viewDiv === this.registerDiv) {
            this.registerDiv.style.display = 'block';
        } else {
            this.registerDiv.style.display = 'None';
        }

        if (viewDiv === this.runningDiv) {
            this.runningDiv.style.display = 'block';
        } else {
            this.runningDiv.style.display = 'None';
        }
    }

    updateCanvas(x, y) {
        const px = clamp(this.canvas.width / 2 + x * this.canvas.width / 2, 0, this.canvas.width);
        const py = clamp(this.canvas.height / 2 + y * this.canvas.height / 2, 0, this.canvas.height);

        this.ctx.clearRect(0, 0, this.canvas.width, this.canvas.height);
        this.ctx.beginPath();
        this.ctx.fillStyle = "rgb(0,0,0)";
        this.ctx.moveTo(this.canvas.width / 2, this.canvas.height / 2);
        this.ctx.lineTo(px, py);
        this.ctx.stroke();
    }

    onFormSubmit(event) {
        event.preventDefault();

        const playerName = this.nameInput.value;
        if (!playerName || playerName.length < 3) {
            this.showError('Player name must be at least 3 characters long');
            return;
        }

        const phoneNumber = this.phoneNumberInput.value;
        if (phoneNumber.length !== 8) {
            this.showError('Phone number must be 8 characters long');
            return;
        }

        this.phoneNumber = phoneNumber;
        this.playerName = playerName.trim();
        this.state = 'connecting';
        this.changeView(this.connectingDiv);

        connection
            .start()
            .then(() => this.onConnected())
            .catch((error) => this.showError(error));
    }

    async onConnected() {
        console.log('Connected to server');

        connection.on('GameNew', (gameId) => {
            console.log(`New game '${gameId}', joining`);
            this.gameId = gameId;
            this.sendData = false;

            connection.send('PlayerJoinGame', gameId, this.playerName)
                .then(() => console.log(`Player '${this.playerName}' joined game '${gameId}'`))
                .catch(e => console.error('Error joining game', e));

        });

        connection.on('GameStart', (gameId) => {
            if (this.gameId === gameId) {
                this.sendData = true;
                console.log(`Game staring '${gameId}', sending data`);
            } else {
                console.warn(`Game staring '${gameId}', incorrect game id`);
            }
        });

        connection.on('GameEnd', () => {
            console.log('Game ended, stopping data');
            this.sendData = false;
            this.gameId = null
        });

        await connection.send('PlayerJoin', this.playerName, this.phoneNumber);
        console.log('Player joined');
        this.state = 'running';
        this.changeView(this.runningDiv);
    }

    onDeviceMotion(event) {
        if (this.state === 'loading') {
            if (event.accelerationIncludingGravity.x !== null &&
                event.accelerationIncludingGravity.y !== null &&
                event.accelerationIncludingGravity.z !== null) {
                this.state = 'register';
                this.changeView(this.registerDiv);
            } else {
                this.showError('Device Motion is not supported');
            }
            return;
        }

        if (this.state === 'running') {
            let x = event.accelerationIncludingGravity.x;
            let y = event.accelerationIncludingGravity.y;
            let z = event.accelerationIncludingGravity.z;

            const mag = Math.sqrt(x * x + y * y + z * z);
            if (mag > 1.0) {
                x /= mag;
                y /= mag;
            } else {
                x = 0.0;
                y = 0.0;
            }

            if (ios) {
                x = -x;
                y = -y;
            }

            const now = new Date();
            const delta = now - this.lastSent;

            if (this.sendData && this.gameId && !this.sending && delta > 50) {
                this.sending = true;
                this.lastSent = now;
                connection
                    .send('PlayerUpdate', this.gameId, x, y)
                    .finally(() => this.sending = false)
                    .catch(e => console.error(e));
            }

            this.updateCanvas(-x, y);
        }
    }
}

const application = new Application();
application.load()
