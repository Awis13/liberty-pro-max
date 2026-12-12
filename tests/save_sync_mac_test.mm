// save_sync_mac.mm's failure paths, with the devicectl runner replaced:
// a listing that fails for any reason other than "no folder there" reads
// as unreachable, never as "the device has no saves" (which used to push
// every Mac save over the device's), and the device's copy is backed up
// before a push replaces it.

#import <Foundation/Foundation.h>

#include <cstdio>
#include <cstdlib>

#import "../src/save_sync_mac.mm"

namespace {

int g_failures = 0;

void Check(bool ok, const char* what) {
  std::printf("%s %s\n", ok ? "ok" : "FAIL", what);
  if (!ok) g_failures++;
}

// The fake devicectl: the listing is `g_listing` (nil with `g_listing_err`
// when the command fails); copies are recorded in order, and a "from"
// copy writes the device's body to its destination.
NSDictionary* g_listing = nil;
NSString* g_listing_err = @"";
NSMutableArray<NSString*>* g_copies = nil;

NSString* g_remote_body = @"remote-body";

NSDictionary* FakeDevicectl(NSArray<NSString*>* args, NSString** err) {
  if ([args containsObject:@"files"]) {
    if (err) *err = g_listing_err;
    return g_listing;
  }
  if ([args containsObject:@"from"]) {
    [g_copies addObject:@"from"];
    NSString* dest = args.lastObject;
    [NSFileManager.defaultManager createDirectoryAtPath:dest.stringByDeletingLastPathComponent
                                            withIntermediateDirectories:YES attributes:nil error:nil];
    return [g_remote_body writeToFile:dest atomically:YES encoding:NSUTF8StringEncoding error:nil] ? @{} : nil;
  }
  if ([args containsObject:@"to"]) {
    [g_copies addObject:@"to"];
    return @{};
  }
  return @{};
}

NSString* ISO(NSDate* d) {
  NSISO8601DateFormatter* f = [NSISO8601DateFormatter new];
  f.formatOptions = NSISO8601DateFormatWithInternetDateTime | NSISO8601DateFormatWithFractionalSeconds;
  return [f stringFromDate:d];
}

}  // namespace

int main() {
  @autoreleasepool {
    DevicectlFn = &FakeDevicectl;
    g_copies = [NSMutableArray array];
    char root[] = "/tmp/gtaiv-save-sync-test.XXXXXX";
    if (!mkdtemp(root)) {
      std::perror("mkdtemp");
      return 1;
    }
    NSString* base = @(root);
    NSString* localRoot = [base stringByAppendingPathComponent:@"local"];
    NSString* user = [localRoot stringByAppendingPathComponent:@"user_x"];
    NSString* save = [user stringByAppendingPathComponent:@"SGTA400"];
    [NSFileManager.defaultManager createDirectoryAtPath:user withIntermediateDirectories:YES attributes:nil error:nil];
    [@"local-body" writeToFile:save atomically:YES encoding:NSUTF8StringEncoding error:nil];
    NSDate* localTime = [NSDate dateWithTimeIntervalSince1970:1700000000];
    [NSFileManager.defaultManager setAttributes:@{NSFileModificationDate : localTime} ofItemAtPath:save error:nil];
    NSString* backups = [base stringByAppendingPathComponent:@"backups"];
    NSString* rel = @"user_x/SGTA400";

    // A failed listing (device unreachable): nothing is pushed or backed up.
    g_listing = nil;
    g_listing_err = @"The device is not responding";
    SyncDevice(@"dev", @"TV", @"app", @"root", localRoot, backups);
    Check(g_copies.count == 0, "a failed listing syncs nothing");
    Check([@"local-body" isEqualToString:[NSString stringWithContentsOfFile:save encoding:NSUTF8StringEncoding error:nil]],
          "the Mac save is untouched");

    // No folder there yet: an empty device, the Mac save goes up.
    g_listing = nil;
    g_listing_err = @"Error: The specified directory does not exist";
    SyncDevice(@"dev", @"TV", @"app", @"root", localRoot, backups);
    Check([g_copies isEqualToArray:@[ @"to" ]], "a missing folder reads as a new device: the save goes up");

    // The device has an older copy: it is backed up before the push.
    [g_copies removeAllObjects];
    NSDate* older = [localTime dateByAddingTimeInterval:-3600];
    g_listing = @{@"files" : @[ @{@"relativePath" : rel,
                                   @"resources" : @{@"isDirectory" : @NO},
                                   @"metadata" : @{@"lastModDate" : ISO(older)}} ]};
    SyncDevice(@"dev", @"TV", @"app", @"root", localRoot, backups);
    Check([g_copies isEqualToArray:@[ @"from", @"to" ]], "the device copy is backed up before it is replaced");
    NSString* kept = [backups stringByAppendingPathComponent:@"TV/user_x/SGTA400"];
    Check([@"remote-body" isEqualToString:[NSString stringWithContentsOfFile:kept encoding:NSUTF8StringEncoding error:nil]],
          "the backup holds the device's copy");

    // The device's newer copy arrives empty (the listing carries no size):
    // the live Mac save is not replaced by it.
    [g_copies removeAllObjects];
    g_remote_body = @"";
    NSDate* newer = [localTime dateByAddingTimeInterval:3600];
    g_listing = @{@"files" : @[ @{@"relativePath" : rel,
                                   @"resources" : @{@"isDirectory" : @NO},
                                   @"metadata" : @{@"lastModDate" : ISO(newer)}} ]};
    SyncDevice(@"dev", @"TV", @"app", @"root", localRoot, backups);
    Check([@"local-body" isEqualToString:[NSString stringWithContentsOfFile:save encoding:NSUTF8StringEncoding error:nil]],
          "an empty download does not replace the live save");

    [NSFileManager.defaultManager removeItemAtPath:base error:nil];
  }
  if (g_failures) {
    std::fprintf(stderr, "%d failure(s)\n", g_failures);
    return 1;
  }
  std::puts("save_sync_mac: ok");
  return 0;
}
