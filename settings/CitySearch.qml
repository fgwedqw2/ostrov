// City search on Open-Meteo: a field, a button and the results; a click sets the place.
// Used by the weather page and the first-run window.
import QtQuick
import qs.core
import qs.services

Column {
    id: cs
    property var results: []
    property string status: ""              // "", "searching", "none"
    property int fieldWidth: 300
    signal placed()

    function find(t) {
        t = t.trim();
        if (!t) return;
        status = "searching";
        results = [];
        Weather.search(t, r => { cs.results = r; cs.status = r.length ? "" : "none"; });
    }
    function pick(place) {
        // clear the field before the list: emptying the list destroys the row that was clicked
        q.text = "";
        results = [];
        Weather.setPlace(place);
        placed();
    }

    width: parent.width
    spacing: 10
    Row {
        spacing: 8
        STextField {
            id: q
            width: cs.fieldWidth
            placeholder: I18n.tr("settings.weather.searchHint")
            onAccepted: t => cs.find(t)
        }
        SButton { label: I18n.tr("settings.weather.find"); icon: "\ue30c"; busy: cs.status === "searching"; enabled: q.text.trim() !== ""; onClicked: cs.find(q.text) }
    }
    Text {
        visible: cs.status === "none"
        text: I18n.tr("settings.weather.notFound")
        color: Theme.orange
        font.family: Theme.font; font.pixelSize: 13
    }
    Column {
        width: parent.width
        visible: cs.results.length > 0
        Repeater {
            model: cs.results
            delegate: Item {
                id: row
                required property var modelData
                width: parent.width; height: 44
                Rectangle { anchors.fill: parent; radius: 9; color: rma.containsMouse ? Ui.hover : "transparent" }
                Column {
                    x: 10; anchors.verticalCenter: parent.verticalCenter
                    Text {
                        text: row.modelData.name
                        color: Theme.text
                        font.family: Theme.font; font.pixelSize: 14; font.weight: Font.Medium
                    }
                    Text {
                        text: [row.modelData.region, row.modelData.country].filter(x => x).join(", ")
                        color: Theme.dim
                        font.family: Theme.font; font.pixelSize: 12
                    }
                }
                Text {
                    anchors.right: parent.right; anchors.rightMargin: 10
                    anchors.verticalCenter: parent.verticalCenter
                    text: row.modelData.lat.toFixed(2) + ", " + row.modelData.lon.toFixed(2)
                    color: Theme.faint
                    font.family: Theme.font; font.pixelSize: 12
                    font.features: { "tnum": 1 }
                }
                MouseArea {
                    id: rma
                    anchors.fill: parent
                    hoverEnabled: true
                    cursorShape: Qt.PointingHandCursor
                    onClicked: cs.pick(row.modelData)
                }
            }
        }
    }
}
