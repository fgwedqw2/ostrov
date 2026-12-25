// A scrolling settings page with a big title.
import QtQuick
import qs.core

Flickable {
    id: pg
    property string title
    default property alias sections: col.data
    clip: true
    contentWidth: width
    contentHeight: col.y + col.height + 32
    boundsBehavior: Flickable.StopAtBounds
    flickDeceleration: 4000
    Text {
        x: 28; y: 22
        text: pg.title
        color: Theme.text
        font.family: Theme.display; font.pixelSize: 26; font.weight: Font.DemiBold
        font.letterSpacing: -0.4
    }
    Column {
        id: col
        x: 28; y: 72
        width: pg.width - 56
        spacing: 24
    }
    // thin scroll indicator
    Rectangle {
        visible: pg.contentHeight > pg.height
        parent: pg
        x: pg.width - 6; width: 3; radius: 1.5
        y: pg.visibleArea.yPosition * pg.height
        height: pg.visibleArea.heightRatio * pg.height
        color: Theme.alpha(Theme.text, pg.moving ? 0.3 : 0.12)
        Behavior on color { ColorAnimation { duration: 300 } }
    }
}
