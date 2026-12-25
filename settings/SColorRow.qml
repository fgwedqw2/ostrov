// A colour in the custom theme: swatch + #rrggbb.
import QtQuick
import qs.core

SRow {
    id: r
    property string key
    readonly property string stored: Config.get(key) ?? "#000000"
    Row {
        spacing: 10
        Rectangle {
            anchors.verticalCenter: parent.verticalCenter
            width: 28; height: 28; radius: 8
            color: field.valid && field.text.length === 7 ? field.text : r.stored
            border.width: 1; border.color: Ui.line
        }
        STextField {
            id: field
            width: 110
            mono: true
            text: r.stored
            validator: t => /^#[0-9a-fA-F]{6}$/.test(t)
            onEdited: t => { if (/^#[0-9a-fA-F]{6}$/.test(t)) Config.set(r.key, t.toLowerCase()); }
        }
    }
}
