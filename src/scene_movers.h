#pragma once
// The frame's moving things for the motion blur (scene_movers.cpp).

namespace gtaiv_movers {

// On the render thread, once a frame. Nothing without motion blur.
void Give();

}  // namespace gtaiv_movers
