// Runs the scan ordered by the server.
addEventHandler("onRender", function() {
    local job = NpcbScan.job;
    if (job == null) {
        return;
    }

    local started = getTickCount();
    local done = false;

    try {
        do {
            done = job.advance();
        } while (!done && getTickCount() - started < NpcbScan.budgetMs);
    } catch (error) {
        NpcbScan.job = null;
        CSharpProtocol.send(NavScanDoneMessage(job.id, job.rays, job.workMs, "" + error));
        return;
    }

    job.workMs += getTickCount() - started;
    if (!done) {
        return;
    }

    NpcbScan.job = null;
    CSharpProtocol.send(NavScanDoneMessage(job.id, job.rays, job.workMs, ""));
});

CSharpProtocol.on(NavScanStartMessage, function(message) {
    NpcbScan.job = message.width > 0 ? NpcbScanJob(message) : null;
});
