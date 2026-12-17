// launch_failure (src/launch_failure.h): the reason the Mac launcher gives
// for a game that macOS did not start, for an error with a description,
// one with none of its own, one whose description is empty, only spaces or
// nil, and no error. The alert itself and the launcher's calls are not
// run here.

#include "launch_failure.h"

#include <cstdio>

// An error whose description is nil, as no error made by Foundation is.
@interface UndescribedError : NSError
@end

@implementation UndescribedError
- (NSString*)localizedDescription {
  return nil;
}
@end

namespace {

int g_failures = 0;

void Expect(bool ok, const char* what, int line) {
  if (ok) return;
  std::fprintf(stderr, "launch_failure_test.mm:%d: FAILED: %s\n", line, what);
  g_failures++;
}
#define EXPECT(x) Expect((x), #x, __LINE__)

using launch_failure::Reason;

NSError* Described(NSString* description) {
  return [NSError errorWithDomain:@"test.domain" code:-42 userInfo:@{NSLocalizedDescriptionKey: description}];
}

bool NamesDomainAndCode(NSString* reason) {
  return [reason containsString:@"test.domain"] && [reason containsString:@"-42"];
}

// The error's own words reach the player, without the spaces around them.
void TestDescription() {
  EXPECT([Reason(Described(@"It cannot be opened.")) isEqualToString:@"It cannot be opened."]);
  EXPECT([Reason(Described(@"  Not allowed.\n")) isEqualToString:@"Not allowed."]);
}

// An error made without a description: Foundation writes one, and that is
// the reason.
void TestFoundationDescription() {
  NSError* e = [NSError errorWithDomain:@"test.domain" code:-42 userInfo:nil];
  EXPECT(e.localizedDescription.length > 0);
  EXPECT([Reason(e) isEqualToString:e.localizedDescription]);
}

// Nothing to show in the description: the domain and the code instead. The
// first check of each case is that the error is such a one.
void TestNoDescription() {
  NSError* empty = Described(@"");
  EXPECT(empty.localizedDescription.length == 0);
  EXPECT(NamesDomainAndCode(Reason(empty)));

  NSError* spaces = Described(@" \n\t");
  EXPECT([spaces.localizedDescription isEqualToString:@" \n\t"]);
  EXPECT(NamesDomainAndCode(Reason(spaces)));

  NSError* undescribed = [UndescribedError errorWithDomain:@"test.domain" code:-42 userInfo:nil];
  EXPECT(undescribed.localizedDescription == nil);
  EXPECT(NamesDomainAndCode(Reason(undescribed)));
}

// No error: an empty reason, not nil (an alert's text may not be nil).
void TestNoError() {
  NSString* reason = Reason(nil);
  EXPECT(reason != nil && reason.length == 0);
}

}  // namespace

int main() {
  @autoreleasepool {
    TestDescription();
    TestFoundationDescription();
    TestNoDescription();
    TestNoError();
  }
  if (g_failures) return 1;
  std::puts("launch_failure_test: ok");
  return 0;
}
