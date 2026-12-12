// Optional private API. Built and probed separately so its absence or a
// different ABI cannot disable the public macOS probes or affect the game.
#import <Foundation/Foundation.h>
#include <unistd.h>

extern "C" {
NSDictionary *IOReportCopyChannelsInGroup(NSString*, NSString*, uint64_t, uint64_t, uint64_t) NS_RETURNS_RETAINED;
void *IOReportCreateSubscription(void*, NSMutableDictionary*, NSDictionary**, uint64_t, void*);
NSDictionary *IOReportCreateSamples(void*, NSDictionary*, void*) NS_RETURNS_RETAINED;
NSDictionary *IOReportCreateSamplesDelta(NSDictionary*, NSDictionary*, void*) NS_RETURNS_RETAINED;
NSString *IOReportChannelGetChannelName(NSDictionary*);
NSString *IOReportChannelGetUnitLabel(NSDictionary*);
int64_t IOReportSimpleGetIntegerValue(NSDictionary*, int);
int IOReportStateGetCount(NSDictionary*);
NSString *IOReportStateGetNameForIndex(NSDictionary*,int);
uint64_t IOReportStateGetResidency(NSDictionary*,int);
}

struct Group {
  NSMutableDictionary *channels;
  NSDictionary *last;
  void *sub = nullptr;

  explicit Group(NSString *group) {
    channels = [IOReportCopyChannelsInGroup(group, nil, 0, 0, 0) mutableCopy];
    if (!channels) return;
    NSDictionary *subscribed = nil;
    sub = IOReportCreateSubscription(nullptr, channels, &subscribed, 0, nullptr);
    if (sub) last = IOReportCreateSamples(sub, channels, nullptr);
  }

  NSArray *delta() {
    if (!last) return nil;
    NSDictionary *now = IOReportCreateSamples(sub, channels, nullptr);
    if (!now) return nil;
    NSDictionary *d = IOReportCreateSamplesDelta(last, now, nullptr);
    last = now;
    return d[@"IOReportChannels"];
  }
};

int main(int argc, char **argv) {
  @autoreleasepool {
    Group energy(@"Energy Model"), gpu(@"GPU Stats");
    if (!energy.last && !gpu.last) return 2;
    auto p = NSProcessInfo.processInfo;
    double last = p.systemUptime;
    const bool probe = argc == 2 && !strcmp(argv[1], "probe");
    do @autoreleasepool {
      [NSThread sleepForTimeInterval:probe ? .5 : 1.];
      double now = p.systemUptime;
      NSMutableDictionary *out = [@{@"uptime_s": @(now), @"dt_s": @(now-last)} mutableCopy];
      for (NSDictionary *ch in energy.delta()) {
        NSString *name = IOReportChannelGetChannelName(ch);
        if (![name isEqual:@"GPU Energy"] && ![name isEqual:@"CPU Energy"]) continue;
        NSNumber *factor = @{@"mJ": @1e-3, @"uJ": @1e-6, @"nJ": @1e-9}[IOReportChannelGetUnitLabel(ch)];
        int64_t value = IOReportSimpleGetIntegerValue(ch, 0);
        if (factor && value > 0)
          out[[name isEqual:@"GPU Energy"] ? @"gpu_w" : @"cpu_w"] = @(value * factor.doubleValue / (now-last));
      }
      for (NSDictionary *ch in gpu.delta()) {
        if (![IOReportChannelGetChannelName(ch) isEqual:@"GPUPH"]) continue;
        NSMutableDictionary *states = [NSMutableDictionary dictionary];
        for (int i = 0; i < IOReportStateGetCount(ch); ++i) {
          auto ticks = IOReportStateGetResidency(ch, i);
          if (ticks) states[IOReportStateGetNameForIndex(ch, i)] = @(ticks);
        }
        out[@"gpu_ticks"] = states;
      }
      NSData *data = [NSJSONSerialization dataWithJSONObject:out options:0 error:nil];
      fwrite(data.bytes, 1, data.length, stdout);
      puts("");
      fflush(stdout);
      last = now;
    } while (!probe && getppid() != 1);
  }
}
