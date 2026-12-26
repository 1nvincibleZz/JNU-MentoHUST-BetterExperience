#pragma once
// Called only for inbound packets that passed the existing server filter.
inline unsigned int ReceivedEapCode(const unsigned char* frame, unsigned int size) noexcept {
    if (!frame || size < 22 || frame[12] != 0x88 || frame[13] != 0x8e || frame[15] != 0) return 0;
    unsigned int body = (frame[16] << 8) | frame[17];
    unsigned int length = (frame[20] << 8) | frame[21];
    if (length < 4 || length > body || body > size - 18) return 0;
    return frame[18] >= 1 && frame[18] <= 4 ? frame[18] : 0;
}
