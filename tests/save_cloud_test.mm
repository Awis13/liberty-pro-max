// The iCloud save sync (src/save_cloud.mm), run as the game runs it, on a
// data folder and a "container" that are both temporary directories
// (XDG_DATA_HOME, GTAIV_ICLOUD_DIR). No iCloud and no real save is touched.

#import <CommonCrypto/CommonDigest.h>
#import <Foundation/Foundation.h>

#include <cstdio>
#include <cstdlib>

#include "save_paths.h"

extern "C" void GtaivCloudSavesStart();
extern "C" void GtaivCloudSavesFlush();

namespace {

int g_failures = 0;

void Expect(bool ok, const char* what, int line) {
  if (ok) return;
  std::fprintf(stderr, "save_cloud_test.mm:%d: FAILED: %s\n", line, what);
  g_failures++;
}
#define EXPECT(x) Expect((x), #x, __LINE__)

// Any time well in the past: the sync waits for a file just written.
constexpr double kTime = 1700000000;

NSString* g_local;  // the game's saves folder
NSString* g_cloud;  // the container's Documents

void Write(NSString* path, NSString* text, double time) {
  NSFileManager* fm = NSFileManager.defaultManager;
  [fm createDirectoryAtPath:path.stringByDeletingLastPathComponent withIntermediateDirectories:YES attributes:nil
                      error:nil];
  [text writeToFile:path atomically:NO encoding:NSUTF8StringEncoding error:nil];
  [fm setAttributes:@{NSFileModificationDate : [NSDate dateWithTimeIntervalSince1970:time]} ofItemAtPath:path
              error:nil];
}

NSString* Read(NSString* path) {
  return [NSString stringWithContentsOfFile:path encoding:NSUTF8StringEncoding error:nil];
}

NSString* Local(NSString* rel) { return [g_local stringByAppendingPathComponent:rel]; }

NSString* Cloud(NSString* rel) {
  return [[g_cloud stringByAppendingPathComponent:@"Saves"] stringByAppendingPathComponent:rel];
}

// A copy another device sent: the file and its sidecar.
void WriteCloud(NSString* rel, NSString* text, double time) {
  Write(Cloud(rel), text, time);
  NSData* d = [text dataUsingEncoding:NSUTF8StringEncoding];
  unsigned char h[CC_SHA256_DIGEST_LENGTH];
  CC_SHA256(d.bytes, CC_LONG(d.length), h);
  NSMutableString* sha = [NSMutableString string];
  for (unsigned char c : h) [sha appendFormat:@"%02x", c];
  NSDictionary* m = @{@"time" : @(time), @"sha256" : sha, @"device" : @"other"};
  [[NSJSONSerialization dataWithJSONObject:m options:0 error:nil]
      writeToFile:[Cloud(rel) stringByAppendingString:@".json"] atomically:YES];
}

// What the backups of one save hold, sorted.
NSArray<NSString*>* Backups(NSString* rel) {
  NSString* root = [g_cloud stringByAppendingPathComponent:@"Backups"];
  NSMutableArray<NSString*>* texts = [NSMutableArray array];
  for (NSString* p in [NSFileManager.defaultManager enumeratorAtPath:root])
    if ([p hasSuffix:[@"/" stringByAppendingString:rel]])
      [texts addObject:Read([root stringByAppendingPathComponent:p]) ?: @""];
  [texts sortUsingSelector:@selector(compare:)];
  return texts;
}

// Sent up twice over an older copy: both older copies are still there.
void TestBackupsInCloud() {
  NSString* rel = @"user_a/SGTA400";
  Write(Local(rel), @"v1", kTime);
  GtaivCloudSavesStart();
  EXPECT([Read(Cloud(rel)) isEqualToString:@"v1"]);
  Write(Local(rel), @"v2", kTime + 100);
  GtaivCloudSavesFlush();
  Write(Local(rel), @"v3", kTime + 200);
  GtaivCloudSavesFlush();
  EXPECT([Read(Cloud(rel)) isEqualToString:@"v3"]);
  EXPECT([Backups(rel) isEqualToArray:(@[ @"v1", @"v2" ])]);
}

// The same for a save replaced here twice.
void TestBackupsHere() {
  NSString* rel = @"user_a/SGTA401";
  Write(Local(rel), @"here", kTime);
  WriteCloud(rel, @"there1", kTime + 100);
  GtaivCloudSavesStart();
  EXPECT([Read(Local(rel)) isEqualToString:@"there1"]);
  WriteCloud(rel, @"there2", kTime + 200);
  GtaivCloudSavesStart();
  EXPECT([Read(Local(rel)) isEqualToString:@"there2"]);
  EXPECT([Backups(rel) isEqualToArray:(@[ @"here", @"there1" ])]);
}

}  // namespace

int main() {
  @autoreleasepool {
    NSFileManager* fm = NSFileManager.defaultManager;
    NSString* root = [NSTemporaryDirectory() stringByAppendingPathComponent:NSUUID.UUID.UUIDString];
    g_cloud = [root stringByAppendingPathComponent:@"cloud"];
    NSString* data = [root stringByAppendingPathComponent:@"data"];
    g_local = [[data stringByAppendingPathComponent:@"gtaiv"] stringByAppendingPathComponent:@(save_paths::kSavesRel)];
    if (![fm createDirectoryAtPath:g_cloud withIntermediateDirectories:YES attributes:nil error:nil] ||
        setenv("GTAIV_ICLOUD_DIR", g_cloud.fileSystemRepresentation, 1) ||
        setenv("XDG_DATA_HOME", data.fileSystemRepresentation, 1) || setenv("GTAIV_SAVE_SYNC", "1", 1))
      return 1;
    TestBackupsInCloud();
    TestBackupsHere();
    [fm removeItemAtPath:root error:nil];
  }
  if (g_failures) return 1;
  std::puts("save_cloud_test: ok");
  return 0;
}
