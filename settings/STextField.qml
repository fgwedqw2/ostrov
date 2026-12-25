// One-line text input. accepted() on Enter; edited(text) on every change.
import QtQuick
import qs.core

Item {
    id: tf
    property alias text: input.text
    property string placeholder
    property bool mono: false
    property var validator: null            // text => bool, red border when false
    readonly property bool valid: !validator || text === "" || validator(text)
    signal accepted(string text)
    signal edited(string text)
    width: 240; height: 32
    function focusIn() { input.forceActiveFocus(); }
    Rectangle {
        anchors.fill: parent; radius: 9
        color: Ui.field
        border.width: input.activeFocus || !tf.valid ? 1.5 : 0
        border.color: tf.valid ? Ui.accent : Ui.danger
    }
    TextInput {
        id: input
        anchors.fill: parent
        anchors.leftMargin: 11; anchors.rightMargin: 11
        verticalAlignment: TextInput.AlignVCenter
        color: Theme.text
        selectionColor: Theme.alpha(Ui.accent, 0.5)
        selectedTextColor: Theme.text
        font.family: tf.mono ? "monospace" : Theme.font; font.pixelSize: 13
        clip: true
        selectByMouse: true
        onAccepted: tf.accepted(text)
        onTextEdited: tf.edited(text)
        Text {
            visible: !input.text && !input.activeFocus
            anchors.verticalCenter: parent.verticalCenter
            text: tf.placeholder
            color: Theme.faint
            font: input.font
        }
    }
}
