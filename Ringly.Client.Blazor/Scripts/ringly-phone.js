// The browser's half of BrowserCallClient, BrowserPhonePlatform and BrowserRingtonePlayer.
import { Inviter, Registerer, SessionState, UserAgent } from "sip.js";

const answerTimeout = 15_000;
const reconnectDelay = 3_000;
const busyHere = 486;

export function createPhone(dotNetPhone, options) {
    return new Phone(dotNetPhone, options);
}

class Phone {
    constructor(dotNetPhone, options) {
        this.dotNetPhone = dotNetPhone;
        this.options = options;
        this.sessionCount = 0;
        this.videoElements = new Map();
        this.leavePage = () => this.userAgent?.stop();
        window.addEventListener("pagehide", this.leavePage);
    }

    // Returns what went wrong, or null.
    async signIn(extension, password) {
        await this.signOut();
        const userAgent = this.createUserAgent(extension, password);

        try {
            await withTimeout(userAgent.start());
        } catch {
            await ignoreErrors(() => userAgent.stop());

            return "The phone server didn't answer.";
        }

        const registerer = new Registerer(userAgent, { expires: 120 });
        const error = await this.register(registerer);

        if (error) {
            await ignoreErrors(() => userAgent.stop());

            return error;
        }

        this.userAgent = userAgent;
        this.registerer = registerer;

        registerer.stateChange.addListener(state => {
            if (state === "Unregistered" && this.registerer === registerer) {
                this.keepSignedIn(userAgent, registerer);
            }
        });

        this.publish("Registered");

        return null;
    }

    async signOut() {
        const { userAgent, registerer } = this;
        this.userAgent = null;
        this.registerer = null;

        if (registerer && userAgent.isConnected()) {
            await ignoreErrors(() => withTimeout(new Promise((resolve, reject) =>
                registerer.unregister({ requestDelegate: { onAccept: resolve, onReject: resolve } }).catch(reject)), 2_000));
        }

        if (userAgent) {
            await ignoreErrors(() => userAgent.stop());
        }
    }

    // Returns the call's id at once. Events tell what becomes of it.
    call(extension, includesVideo) {
        if (!this.userAgent) {
            throw new Error("Sign in before calling.");
        }

        if (this.currentCall) {
            throw new Error("There is already a call.");
        }

        const target = UserAgent.makeURI(`sip:${encodeURIComponent(extension)}@${this.host}`);

        if (!target) {
            throw new Error(`"${extension}" can't be called.`);
        }

        const session = new Inviter(this.userAgent, target, {
            sessionDescriptionHandlerOptions: this.createMediaOptions(includesVideo)
        });

        const call = this.trackCall(session, extension, includesVideo);
        this.publish("CallPlaced", call);

        session.invite({
            requestDelegate: {
                onReject: response => call.reason = describeRejection(response.message)
            }
        }).catch(error => {
            call.reason ??= describeMediaError(error);
            this.endCall(call);
        });

        return call.id;
    }

    async answer(id) {
        const call = this.findCall(id);

        await call.session.accept({
            sessionDescriptionHandlerOptions: this.createMediaOptions(call.includesVideo)
        });
    }

    async hangUp(id) {
        if (this.currentCall?.id !== id) {
            return;
        }

        const call = this.currentCall;
        call.isEndedHere = true;

        if (call.session.state === SessionState.Established) {
            await call.session.bye();
        } else if (call.isIncoming) {
            await call.session.reject({ statusCode: busyHere });
        } else {
            await call.session.cancel();
        }
    }

    sendDigits(id, digits) {
        const { session } = this.findCall(id);

        if (!session.sessionDescriptionHandler?.sendDtmf(digits)) {
            throw new Error("The keys couldn't be sent.");
        }
    }

    setTrackEnabled(kind, isEnabled) {
        const connection = this.currentCall?.session.sessionDescriptionHandler?.peerConnection;

        for (const sender of connection?.getSenders() ?? []) {
            if (sender.track?.kind === kind) {
                sender.track.enabled = isEnabled;
            }
        }
    }

    // Asks for the microphone before a call rather than in the middle of one.
    async requestMicrophone() {
        if (!navigator.mediaDevices) {
            console.warn("Ringly: browsers only allow the microphone on https pages and on localhost.");

            return false;
        }

        try {
            const stream = await navigator.mediaDevices.getUserMedia({ audio: true });
            stream.getTracks().forEach(track => track.stop());

            return true;
        } catch (error) {
            console.warn("Ringly: the microphone can't be used.", error);

            return false;
        }
    }

    attachVideo(element, isLocal) {
        this.videoElements.set(element, isLocal);
        this.showVideo();
    }

    playRingtone(isIncoming) {
        this.stopRingtone();
        this.ringtone = startRingtone(isIncoming);
    }

    stopRingtone() {
        this.ringtone?.close();
        this.ringtone = null;
    }

    async dispose() {
        window.removeEventListener("pagehide", this.leavePage);
        this.stopRingtone();
        this.dotNetPhone = null;
        await this.signOut();
    }

    createUserAgent(extension, password) {
        this.host = new URL(this.options.server).hostname;

        const userAgent = new UserAgent({
            uri: UserAgent.makeURI(`sip:${encodeURIComponent(extension)}@${this.host}`),
            authorizationUsername: extension,
            authorizationPassword: password,
            logLevel: "error",
            transportOptions: { server: this.options.server, keepAliveInterval: 30 },
            sessionDescriptionHandlerFactoryOptions: {
                // Without this, a TURN server that can't be reached holds every call up for 5 seconds.
                iceGatheringTimeout: 2_000,
                peerConnectionConfiguration: { iceServers: this.options.iceServers }
            },
            delegate: {
                onInvite: invitation => this.receiveCall(invitation),
                onDisconnect: error => {
                    if (error && this.userAgent === userAgent) {
                        this.keepSignedIn(userAgent, this.registerer);
                    }
                }
            }
        });

        return userAgent;
    }

    createMediaOptions(includesVideo) {
        return { constraints: { audio: true, video: includesVideo }, iceGatheringTimeout: 2_000 };
    }

    async register(registerer) {
        try {
            return await withTimeout(new Promise((resolve, reject) =>
                registerer.register({
                    requestDelegate: {
                        onAccept: () => resolve(null),
                        onReject: response => resolve(describeSignInRejection(response.message))
                    }
                }).catch(reject)));
        } catch {
            return "The phone server didn't answer.";
        }
    }

    // After the network or the server was gone.
    async keepSignedIn(userAgent, registerer) {
        if (this.reconnectingAgent === userAgent) {
            return;
        }

        this.reconnectingAgent = userAgent;
        this.publish("RegistrationLost");

        while (this.userAgent === userAgent) {
            await new Promise(resolve => setTimeout(resolve, reconnectDelay));

            if (this.userAgent !== userAgent) {
                break;
            }

            if (!userAgent.isConnected()) {
                await ignoreErrors(() => withTimeout(userAgent.reconnect()));
            }

            if (userAgent.isConnected() && await this.register(registerer) === null) {
                this.publish("Registered");
                break;
            }
        }

        // Someone may have signed in again meanwhile, with an agent that needs this itself.
        if (this.reconnectingAgent === userAgent) {
            this.reconnectingAgent = null;
        }
    }

    receiveCall(invitation) {
        if (this.currentCall) {
            invitation.reject({ statusCode: busyHere });

            return;
        }

        const includesVideo = /^m=video [1-9]/m.test(invitation.body ?? "");
        const call = this.trackCall(invitation, invitation.remoteIdentity.uri.user ?? "", includesVideo);
        call.isIncoming = true;
        this.publish("IncomingCall", call);
    }

    trackCall(session, remoteExtension, includesVideo) {
        const call = { id: `call-${++this.sessionCount}`, session, remoteExtension, includesVideo };
        this.currentCall = call;

        session.stateChange.addListener(state => {
            if (state === SessionState.Established) {
                call.isAnswered = true;
                this.playCall(call);
                this.showVideo();
                this.publish("CallAnswered", call);
            } else if (state === SessionState.Terminated) {
                this.endCall(call);
            }
        });

        return call;
    }

    playCall(call) {
        call.audio = new Audio();
        call.audio.srcObject = call.session.sessionDescriptionHandler.remoteMediaStream;

        call.audio.play().catch(error => {
            // Hanging up while it starts isn't a failure.
            if (this.currentCall === call) {
                this.publish("SoundFailed", call, `The browser doesn't play the call. ${error.message}`);
            }
        });
    }

    endCall(call) {
        if (this.currentCall !== call) {
            return;
        }

        this.currentCall = null;

        if (call.audio) {
            call.audio.pause();
            call.audio.srcObject = null;
        }

        this.showVideo();
        const isFailed = !call.isAnswered && !call.isIncoming && !call.isEndedHere;
        this.publish(isFailed ? "CallFailed" : "CallHungup", call, isFailed ? call.reason : null);
    }

    // Sound is played by playCall, so that it doesn't depend on a video element being on the page.
    showVideo() {
        const handler = this.currentCall?.includesVideo ? this.currentCall.session.sessionDescriptionHandler : null;

        for (const [element, isLocal] of this.videoElements) {
            if (!element.isConnected) {
                this.videoElements.delete(element);
                continue;
            }

            element.muted = true;
            element.srcObject = (isLocal ? handler?.localMediaStream : handler?.remoteMediaStream) ?? null;
        }
    }

    findCall(id) {
        if (this.currentCall?.id !== id) {
            throw new Error("That call has ended.");
        }

        return this.currentCall;
    }

    publish(eventType, call, reason) {
        this.dotNetPhone?.invokeMethodAsync(
            "HandleEvent",
            eventType,
            call?.id ?? "",
            call?.remoteExtension ?? "",
            call?.includesVideo ?? false,
            reason ?? "");
    }
}

function describeSignInRejection({ statusCode, reasonPhrase }) {
    return [401, 403, 404, 407].includes(statusCode)
        ? "The extension or password is wrong."
        : `The phone server refused: ${statusCode} ${reasonPhrase}.`;
}

function describeRejection({ statusCode, reasonPhrase }) {
    return `${statusCode} ${reasonPhrase}`;
}

function describeMediaError(error) {
    return error?.name === "NotAllowedError" || error?.name === "NotFoundError"
        ? "the microphone or camera can't be used"
        : error?.message ?? "";
}

// The same tones as Ringly.Client.Audio's RingtonePlayer.
function startRingtone(isIncoming) {
    const context = new AudioContext();
    const oscillator = context.createOscillator();
    const volume = context.createGain();
    const cycle = isIncoming ? 3 : 5;
    volume.gain.value = 0;
    oscillator.frequency.value = 425;
    oscillator.connect(volume).connect(context.destination);

    // An hour of ringing.
    for (let start = context.currentTime; start < 3600; start += cycle) {
        if (isIncoming) {
            for (const burst of [start, start + 0.6]) {
                volume.gain.setValueAtTime(0.3, burst);
                volume.gain.setValueAtTime(0, burst + 0.4);

                for (let note = 0; note < 8; note++) {
                    oscillator.frequency.setValueAtTime(note % 2 === 0 ? 880 : 1108, burst + note * 0.05);
                }
            }
        } else {
            volume.gain.setValueAtTime(0.1, start);
            volume.gain.setValueAtTime(0, start + 1);
        }
    }

    oscillator.start();

    return context;
}

async function withTimeout(promise, milliseconds = answerTimeout) {
    let timer;

    try {
        return await Promise.race([
            promise,
            new Promise((_, reject) => {
                timer = setTimeout(() => reject(new Error("Timed out.")), milliseconds);
            })
        ]);
    } finally {
        clearTimeout(timer);
    }
}

async function ignoreErrors(action) {
    try {
        await action();
    } catch (error) {
        console.debug("Ringly:", error);
    }
}
