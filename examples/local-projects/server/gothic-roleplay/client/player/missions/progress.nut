// The counter of gathered things.
MissionProgress <- {
    toast = null,
    time = 5000,
};

function missionProgressText(message) {
    if (message.have < message.need) {
        return message.item + ": " + message.have + " / " + message.need;
    }

    local text = message.item + tr(": you have everything now.");
    return message.receiver != "" ? text + " " + message.receiver + " czeka." : text;
}

function missionProgressShow(message) {
    local text = missionProgressText(message);
    local toast = MissionProgress.toast;

    if (toast != null && Ui.toasts.find(toast) != null) {
        toast.set({ text = text, until = getTickCount() + MissionProgress.time });
        return;
    }

    MissionProgress.toast = Ui.toast(text, MissionProgress.time).weakref();
}
