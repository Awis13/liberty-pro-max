// What .NET mods draw over the picture (dotnet_mods_draw.mm): the list of
// one frame, taken by the present.
#pragma once

#include <cstdint>

struct GtaivToastBitmap;

// The frame's drawing (dotnet/ScriptHookDotNet/Graphics.cs writes it) for a
// screen of w x h; none with a size of 0.
void GtaivDotnetSetDraw(const uint8_t* data, uint32_t bytes, uint32_t w, uint32_t h);

// The drawing as one picture for the present; false when there is none.
bool GtaivDotnetOverlay(int view_px_w, int view_px_h, GtaivToastBitmap* out);
