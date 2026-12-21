// The Mac launcher's height arithmetic (launcher_mac.mm), in points.

#pragma once

#include <algorithm>

namespace launcher_height {

// The smallest height the launcher asks for on a screen that has room.
inline constexpr double kMinHeight = 500;
// What the window grows by for the line under its buttons.
inline constexpr double kPreparingLine = 30;

// The tallest window frame for a screen's visible height.
inline double MaxFrameHeight(double visible) { return std::max(520.0, visible - 48); }

// The content height at which the General tab shows all of its document:
// `content` is the current height, `clip` the part of `document` it shows,
// all three from one layout. The screen's limit wins over kMinHeight.
inline double InitialContentHeight(double content, double document, double clip, double max_content) {
  return std::min(std::max(content + document - clip, kMinHeight), max_content);
}

// The frame height with the line under the buttons shown: it grows as far
// as the screen allows and never shrinks.
inline double ShownHeight(double frame, double max_frame) {
  return std::max(frame, std::min(frame + kPreparingLine, max_frame));
}

// The frame height with that line hidden again: `added` is what showing it
// really added (nothing for a window already at its tallest).
inline double HiddenHeight(double frame, double added) {
  return std::max(frame - added, std::min(frame, kMinHeight));
}

}  // namespace launcher_height
