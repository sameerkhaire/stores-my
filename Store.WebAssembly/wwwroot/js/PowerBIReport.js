var report = null
function embedPowerBIReport(embedConfig) {
    var dotNetRef = embedConfig.dotNetObjectReference;
    var tenantId = embedConfig.tenantId;
    var userLocations = embedConfig.userLocations;
    var userName = embedConfig.userName;
    var filterPaneVisible = embedConfig.showFilterPane;
    var models = window['powerbi-client'].models;
    var reportContainer = document.getElementById(embedConfig.containerId);

    report = powerbi.embed(reportContainer, {
        type: embedConfig.type,
        id: embedConfig.id,
        embedUrl: embedConfig.embedUrl,
        accessToken: embedConfig.accessToken,
        tokenType: models.TokenType.Embed,
        settings: {
            panes: {
                filters: { visible: filterPaneVisible }, pageNavigation: { visible: false }
            },
            navContentPaneEnabled: true
        }
    });

    report.on("loaded", async function () {
        var pages = await report.getPages();
        if (pages) {
            const myPages = pages
                .filter(p => p.visibility == 0)
                .map(p => ({
                    pageId: p.name,
                    pageName: p.displayName,
                }));
            dotNetRef.invokeMethodAsync("OnReportPagesLoaded", myPages);
        }

        //Apply Date slicer
        await applyMTD();

        await applyFilterToLoggedInUser(tenantId, userName, userLocations);
    });

    report.on("pageChanged", async function () {
        var pages = await report.getPages();
        if (pages) {
            const myPages = pages
                .filter(p => p.visibility == 0)
                .map(p => ({
                    pageId: p.name,
                    pageName: p.displayName,
                }));
            dotNetRef.invokeMethodAsync("OnReportPagesLoaded", myPages);
        }

        //Apply Date slicer
        await applyMTD();

        await applyFilterToLoggedInUser(tenantId, userName, userLocations);

    });

    // report.off removes all event handlers for a specific event
    report.off("dataSelected");

    // report.on will add an event listener.
    report.on("dataSelected", function (event) {
        
        //This code will triggger data selected event in reports page, will be used in future
        //let data = event.detail;
        //dotNetRef.invokeMethodAsync("OnDataSelected", data);
    });
}

async function applyFilterToLoggedInUser(tenantId, userId, userLocations) {
    try {
        const pages = await report.getPages();
        const page = pages.find(p => p.isActive);
        const visuals = await page.getVisuals();
        var models = window['powerbi-client'].models;
        var mainFilters = [];
        // 1. Create Slicer for TenantId

        // Find slicer titled Transaction Status
        const tenantIdSlicer = visuals.find(v =>
            v.type === "slicer" &&
            v.title &&
            v.title.toLowerCase().trim() === "date"
        );
        const userIdSlicer = visuals.find(v =>
            v.type === "slicer" &&
            v.title &&
            v.title.toLowerCase().trim() === "user"
        );
        const locationSlicer = visuals.find(v =>
            v.type === "slicer" &&
            v.title &&
            v.title.toLowerCase().trim() === "location"
        );
        if (tenantIdSlicer) {
            // Get Slicer State
            const slicerState = await tenantIdSlicer.getSlicerState();
            if (slicerState.filters?.length > 0) {
                const tableName = slicerState.filters[0].target.table;
                const columnName = "TenantId"//slicerState.filters[0].target.column;

                const filter = {
                    $schema: "http://powerbi.com/product/schema#basic",
                    target: {
                        table: tableName,
                        column: columnName
                    },
                    operator: "In",
                    values: [tenantId]
                };

                mainFilters.push(filter);
            }
        }
        /*
        if (userIdSlicer){

            const slicerState = await userIdSlicer.getSlicerState();
            const tableName = slicerState.targets[0].table;
            const columnName = "UserId";

            const userFilter = {
                $schema: "http://powerbi.com/product/schema#basic",
                target: {
                    table: tableName,
                    column: columnName
                },
                operator: "In",
                values: [userId]
            };
            mainFilters.push(userFilter);
        }*/

        if (locationSlicer && userLocations.length > 0) {
            const slicerState = await locationSlicer.getSlicerState();
            const tableName = slicerState.targets[0].table;
            const columnName = "LocationId";

            console.log(userLocations);
            const userLocationFilter = {
                $schema: "http://powerbi.com/product/schema#basic",
                target: {
                    table: tableName,
                    column: columnName
                },
                operator: "In",
                values: userLocations
            };
            mainFilters.push(userLocationFilter);
        }

        if (mainFilters.length == 0) {
            console.log("No value found for filters");
        }
        await page.updateFilters(models.FiltersOperations.Replace, mainFilters);
        console.log("All filters applied successfully");

    } catch (err) {
        console.error("Error applying filter:", err);
    }
}

function ChangePage(pageId) {
    report.setPage(pageId);
}

async function applyMTD() {

    const { start, end } = getMTDRange();
    try {
        const pages = await report.getPages();
        const activePage = pages.find(p => p.isActive);
        const visuals = await activePage.getVisuals();

        // 🔍 FIND SLICER WITH TITLE EXACTLY "Date"
        const slicer = visuals.find(v =>
            v.type === "slicer" &&
            v.title &&
            v.title.toLowerCase().trim() === "date"
        );

        if (!slicer) {
            return;
        }

        const slicerMeta = await slicer.getSlicerState();

        if (!slicerMeta.filters?.length) {
            return;
        }

        const tableName = slicerMeta.filters[0].target.table;
        const columnName = slicerMeta.filters[0].target.column;

        const slicerState = {
            filters: [
                {
                    $schema: "http://powerbi.com/product/schema#advanced",
                    target: { table: tableName, column: columnName },
                    logicalOperator: "And",
                    conditions: [
                        { operator: "GreaterThanOrEqual", value: start },
                        { operator: "LessThanOrEqual", value: end }
                    ]
                }
            ]
        };

        await slicer.setSlicerState(slicerState);

    } catch (err) {
        console.error("Error applying range:", err);
    }
}

function getMTDRange() {
    const now = new Date();

    // 🔹 START DATE = 30 DAYS BEFORE TODAY
    const startDate = new Date(now);
    startDate.setDate(startDate.getDate() - 30);

    function formatLocal(date) {
        const y = date.getFullYear();
        const m = String(date.getMonth() + 1).padStart(2, '0');
        const d = String(date.getDate()).padStart(2, '0');
        const hh = String(date.getHours()).padStart(2, '0');
        const mm = String(date.getMinutes()).padStart(2, '0');
        const ss = String(date.getSeconds()).padStart(2, '0');
        return `${y}-${m}-${d} ${hh}:${mm}:${ss}`;
    }

    return {
        start: formatLocal(new Date(startDate.getFullYear(), startDate.getMonth(), startDate.getDate(), 0, 0, 0)),
        end: formatLocal(new Date(now.getFullYear(), now.getMonth(), now.getDate(), 23, 59, 59))
    };
}