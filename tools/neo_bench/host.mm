// Headless macOS bridge. The helper is run with a clean environment and
// a private home. No connection to the player's defaults suite.
#import <Foundation/Foundation.h>
#import <CoreGraphics/CoreGraphics.h>
#import <IOKit/ps/IOPowerSources.h>
#import <IOKit/ps/IOPSKeys.h>
#include <crt_externs.h>
#include <libproc.h>
#include <sys/sysctl.h>
#include <unistd.h>
#include "launcher_options.h"

static void emit(NSDictionary *d) {
  NSData *data = [NSJSONSerialization dataWithJSONObject:d options:0 error:nil];
  if (!data) exit(2);
  fwrite(data.bytes, 1, data.length, stdout);
  puts("");
  fflush(stdout);
}

static void options() {
  NSData *data = NSFileHandle.fileHandleWithStandardInput.readDataToEndOfFile;
  NSMutableDictionary *copy = [NSPropertyListSerialization propertyListWithData:data
      options:NSPropertyListMutableContainers format:nil error:nil];
  if (![copy isKindOfClass:NSMutableDictionary.class]) exit(2);
  if (copy[kMetalFXKey] && !copy[kAntiAliasingKey])
    copy[kAntiAliasingKey] = [copy[kMetalFXKey] boolValue] ? @2 : @0;
  NSUserDefaults *d = NSUserDefaults.standardUserDefaults;
  RegisterDefaults(d);
  if (![copy[@"StoredChangesOnly"] boolValue])
    [copy removeObjectsForKeys:ClearedOnce(copy, [d volatileDomainForName:NSRegistrationDomain])];
  [d removeVolatileDomainForName:NSArgumentDomain];
  [d setVolatileDomain:copy forName:NSArgumentDomain];
  ApplyOptions(d);
  ApplyLauncherLanguage(d);
  ApplyBloomOwner(d);
  NSMutableDictionary *env = [NSMutableDictionary dictionary];
  for (char **e = *_NSGetEnviron(); *e; ++e) {
    NSString *pair = @(*e);
    NSRange eq = [pair rangeOfString:@"="];
    if (eq.location != NSNotFound && ([pair hasPrefix:@"GTAIV_"] ||
        [pair hasPrefix:@"RECOMP_"] || [pair hasPrefix:@"MTL_HUD_ENABLED="]))
      env[[pair substringToIndex:eq.location]] = [pair substringFromIndex:eq.location+1];
  }
  emit(env);
}

static NSArray *displays() {
  CGDirectDisplayID ids[32];
  uint32_t count = 0;
  if (CGGetOnlineDisplayList(32, ids, &count) != kCGErrorSuccess || !count) exit(2);
  NSMutableArray *out = [NSMutableArray array];
  for (uint32_t i = 0; i < count; ++i) {
    CGDisplayModeRef m = CGDisplayCopyDisplayMode(ids[i]);
    if (!m) exit(2);
    double hz = CGDisplayModeGetRefreshRate(m);
    [out addObject:@{@"id": @(ids[i]), @"main": @(!!CGDisplayIsMain(ids[i])),
      @"built_in": @(!!CGDisplayIsBuiltin(ids[i])), @"mirrored": @(!!CGDisplayIsInMirrorSet(ids[i])),
      @"mode": @[@(CGDisplayModeGetWidth(m)), @(CGDisplayModeGetHeight(m))],
      @"pixels": @[@(CGDisplayModeGetPixelWidth(m)), @(CGDisplayModeGetPixelHeight(m))],
      @"hz": hz > 0 ? @(hz) : (id)NSNull.null}];
    CGDisplayModeRelease(m);
  }
  return out;
}

static NSMutableDictionary *sample(int pid) {
  auto p = NSProcessInfo.processInfo;
  NSArray *states = @[@"nominal", @"fair", @"serious", @"critical"];
  CFTypeRef info = IOPSCopyPowerSourcesInfo();
  auto source = info ? IOPSGetProvidingPowerSourceType(info) : nullptr;
  bool ac = source && CFEqual(source, CFSTR(kIOPSACPowerValue));
  if (info) CFRelease(info);
  xsw_usage swap{};
  size_t size = sizeof(swap);
  bool ok = !sysctlbyname("vm.swapusage", &swap, &size, nullptr, 0);
  rusage_info_v2 usage{};
  bool alive = pid && !proc_pid_rusage(pid, RUSAGE_INFO_V2, (rusage_info_t *)&usage);
  return [@{@"unix_s": @(NSDate.date.timeIntervalSince1970), @"uptime_s": @(p.systemUptime),
    @"thermal": states[p.thermalState], @"ac": @(ac), @"low_power": @(p.lowPowerModeEnabled),
    @"swap_bytes": ok ? @(swap.xsu_used) : (id)NSNull.null,
    @"footprint_bytes": alive ? @(usage.ri_phys_footprint) : (id)NSNull.null} mutableCopy];
}

int main(int argc, char **argv) {
  @autoreleasepool {
    if (argc == 2 && !strcmp(argv[1], "options")) options();
    else if (argc == 2 && !strcmp(argv[1], "system")) {
      auto d = sample(0);
      d[@"displays"] = displays();
      emit(d);
    } else if (argc == 3 && !strcmp(argv[1], "watch")) {
      int pid = atoi(argv[2]);
      double next = NSProcessInfo.processInfo.systemUptime;
      while (true) @autoreleasepool {
        auto d = sample(pid);
        if (d[@"footprint_bytes"] == NSNull.null) break;
        emit(d);
        next += 1;
        [NSThread sleepForTimeInterval:std::max(0., next - NSProcessInfo.processInfo.systemUptime)];
      }
    } else return 2;
  }
}
