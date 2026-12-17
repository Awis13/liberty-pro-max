// What the Mac launcher tells the player when macOS did not start the game
// (launcher_mac.mm, Launch): the reason, as the alert's second line.
// Foundation only: tests/launch_failure_test.mm checks it without a window.
#pragma once

#import <Foundation/Foundation.h>

namespace launch_failure {

// The reason for an error from Launch Services: its own description. An
// error whose description is nil, empty or only spaces is named by its
// domain and code, so that the alert still says which failure it was.
// Empty for no error.
inline NSString* Reason(NSError* error) {
  if (!error) return @"";
  NSString* text = [error.localizedDescription
      stringByTrimmingCharactersInSet:NSCharacterSet.whitespaceAndNewlineCharacterSet];
  if (text.length) return text;
  return [NSString stringWithFormat:@"%@ error %ld", error.domain, long(error.code)];
}

}  // namespace launch_failure
