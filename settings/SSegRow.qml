// A row with a segmented control bound to a config key.
import QtQuick
import qs.core

SRow {
    id: r
    property string key
    property var options: []
    stacked: seg.width > 300
    SSegment {
        id: seg
        options: r.options
        current: Config.get(r.key)
        onPicked: v => Config.set(r.key, v)
    }
}
