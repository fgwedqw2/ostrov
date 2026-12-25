// A titled group of rows on a rounded card.
import QtQuick
import qs.core

Column {
    id: sec
    property string title
    property string footer
    default property alias rows: box.data
    width: parent ? parent.width : 600
    spacing: 8
    Text {
        visible: sec.title !== ""
        x: 4
        text: sec.title.toUpperCase()
        color: Theme.faint
        font.family: Theme.font; font.pixelSize: 11; font.weight: Font.DemiBold
        font.letterSpacing: 0.8
    }
    Rectangle {
        width: parent.width
        height: box.height
        radius: Ui.radius
        color: Ui.card
        border.width: 1; border.color: Ui.line
        Column { id: box; width: parent.width }
    }
    Text {
        visible: sec.footer !== ""
        x: 4; width: parent.width - 8
        text: sec.footer
        color: Theme.faint
        font.family: Theme.font; font.pixelSize: 12
        wrapMode: Text.Wrap
    }
}
