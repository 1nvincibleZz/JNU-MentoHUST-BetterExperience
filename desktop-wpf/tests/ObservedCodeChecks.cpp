#include "../native/ObservedCode.h"
#include <cassert>
#include <initializer_list>

int main() {
    unsigned char frame[22] = {};
    frame[12] = 0x88; frame[13] = 0x8e; frame[17] = 4; frame[21] = 4;
    for (unsigned char code: {3, 4}) {
        frame[18] = code;
        assert(ReceivedEapCode(frame, sizeof(frame)) == code);
    }
    assert(!ReceivedEapCode(frame, 21));
    frame[15] = 1;
    assert(!ReceivedEapCode(frame, sizeof(frame)));
    frame[15] = 0; frame[21] = 8;
    assert(!ReceivedEapCode(frame, sizeof(frame)));
    frame[21] = 4; frame[18] = 0;
    assert(!ReceivedEapCode(frame, sizeof(frame)));
}
