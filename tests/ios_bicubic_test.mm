// Compare the GPU's nine filtered samples with sixteen individual texels.
#import <Metal/Metal.h>
#include "bicubic.h"
#include <algorithm>
#include <cmath>
#include <cstdio>
#include <vector>

static float Weight(float x) {
  x = std::abs(x);
  if (x < 1) return 1 - 2.5f*x*x + 1.5f*x*x*x;
  return -0.5f*(x-1)*(x-2)*(x-2);
}

int main() {
  @autoreleasepool {
    id<MTLDevice> gpu = MTLCreateSystemDefaultDevice();
    if (!gpu) return 77;
    auto queue = [gpu newCommandQueue];
    NSString* source = [@(kBicubicMsl) stringByAppendingString:@(R"(
kernel void upscale(texture2d<float> scene [[texture(0)]],
                    texture2d<float, access::write> out [[texture(1)]],
                    uint2 p [[thread_position_in_grid]]) {
  constexpr sampler s(filter::linear, address::clamp_to_edge);
  float2 uv = (float2(p) + 0.5f) / float2(out.get_width(), out.get_height());
  out.write(pc_bicubic(scene, s, uv), p);
}
)")];
    NSError* error = nil;
    auto lib = [gpu newLibraryWithSource:source options:nil error:&error];
    auto pipeline = lib ? [gpu newComputePipelineStateWithFunction:[lib newFunctionWithName:@"upscale"]
                                                             error:&error] : nil;
    if (!pipeline) { NSLog(@"%@", error); return 1; }

    constexpr int width = 193, height = 89;
    auto texture = [&](int w, int h, MTLTextureUsage usage) {
      auto d = [MTLTextureDescriptor texture2DDescriptorWithPixelFormat:MTLPixelFormatR8Unorm
                                                                  width:w height:h mipmapped:NO];
      d.storageMode = MTLStorageModeShared;
      d.usage = usage;
      return [gpu newTextureWithDescriptor:d];
    };
    auto output = texture(width, height, MTLTextureUsageShaderWrite);
    std::vector<unsigned char> pixels(width*height);
    for (float scale : {0.67f, 0.58f, 0.5f}) {
      int w = std::lround(width*scale), h = std::lround(height*scale);
      std::vector<unsigned char> pattern(w*h);
      for (int y = 0; y < h; ++y) for (int x = 0; x < w; ++x)
        pattern[y*w+x] = (x*37 + y*79) & 255;
      auto scene = texture(w, h, MTLTextureUsageShaderRead);
      [scene replaceRegion:MTLRegionMake2D(0,0,w,h) mipmapLevel:0 withBytes:pattern.data() bytesPerRow:w];
      auto cb = [queue commandBuffer];
      auto e = [cb computeCommandEncoder];
      [e setComputePipelineState:pipeline];
      [e setTexture:scene atIndex:0];
      [e setTexture:output atIndex:1];
      [e dispatchThreads:MTLSizeMake(width,height,1) threadsPerThreadgroup:MTLSizeMake(8,8,1)];
      [e endEncoding];
      [cb commit];
      [cb waitUntilCompleted];
      if (cb.status != MTLCommandBufferStatusCompleted) { NSLog(@"%@", cb.error); return 1; }
      [output getBytes:pixels.data() bytesPerRow:width fromRegion:MTLRegionMake2D(0,0,width,height) mipmapLevel:0];

      for (int y = 0; y < height; ++y) for (int x = 0; x < width; ++x) {
        float u = (x + 0.5f)*w/width - 0.5f, v = (y + 0.5f)*h/height - 0.5f;
        float sum = 0;
        for (int j = int(std::floor(v))-1; j <= int(std::floor(v))+2; ++j)
          for (int i = int(std::floor(u))-1; i <= int(std::floor(u))+2; ++i)
            sum += Weight(u-i)*Weight(v-j)*pattern[std::clamp(j,0,h-1)*w + std::clamp(i,0,w-1)];
        // Allow for hardware sampler precision and 8-bit quantization.
        const int expected = std::clamp(int(std::lround(sum)), 0, 255);
        if (std::abs(pixels[y*width+x] - expected) > 2) {
          std::fprintf(stderr, "%.2f at (%d,%d): expected %d, got %d\n", scale, x, y, expected, pixels[y*width+x]);
          return 1;
        }
      }
    }
    return 0;
  }
}
