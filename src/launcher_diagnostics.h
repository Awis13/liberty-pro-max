// launcher_diagnostics.h: log path helpers and privacy-safe diagnostic summary
// formatting for the Mac launcher ("Reveal Log" and "Copy Diagnostics").

#pragma once

#import <Foundation/Foundation.h>

#include <algorithm>
#include <string>

namespace gtaiv::diagnostics {

inline NSString* LogsDirectory() {
  return [NSHomeDirectory() stringByAppendingPathComponent:@"Library/Logs"];
}

inline NSString* LogFilePath() {
  if (const char* env = std::getenv("GTAIV_LOG"); env && *env) return @(env);
  return [LogsDirectory() stringByAppendingPathComponent:@"gtaiv.log"];
}

// Replaces occurrences of `home` (e.g. "/Users/name") with "~" so diagnostics
// pasted into bug reports do not expose the local username.
inline NSString* RedactHomePath(NSString* text, NSString* home) {
  if (!text.length || !home.length) return text ?: @"";
  NSString* cleanHome = home;
  while (cleanHome.length > 1 && [cleanHome hasSuffix:@"/"])
    cleanHome = [cleanHome substringToIndex:cleanHome.length - 1];
  if (cleanHome.length <= 1) return text;
  return [text stringByReplacingOccurrencesOfString:cleanHome withString:@"~"];
}

// Returns at most the last `maxLines` non-empty-trailing lines of `text`.
inline NSString* TailLines(NSString* text, NSUInteger maxLines) {
  if (!text.length || maxLines == 0) return @"";
  NSArray<NSString*>* lines = [text componentsSeparatedByCharactersInSet:NSCharacterSet.newlineCharacterSet];
  NSUInteger end = lines.count;
  while (end > 0 && lines[end - 1].length == 0) end--;
  if (end == 0) return @"";
  const NSUInteger start = end > maxLines ? end - maxLines : 0;
  NSArray<NSString*>* slice = [lines subarrayWithRange:NSMakeRange(start, end - start)];
  return [slice componentsJoinedByString:@"\n"];
}

// The log's text. A byte that is not UTF-8 (a file name of a mod) must not
// lose the whole log: it is then read as Latin-1.
inline NSString* ReadLog(NSString* path) {
  NSData* data = [NSData dataWithContentsOfFile:path];
  if (!data) return nil;
  return [[NSString alloc] initWithData:data encoding:NSUTF8StringEncoding]
             ?: [[NSString alloc] initWithData:data encoding:NSISOLatin1StringEncoding];
}

// The save sync names the other device, often after the player ("Jane Doe's
// MacBook Air"): "save cloud: <save> from iCloud (<device>)" and
// "save sync: <save> from <device>".
inline NSString* RedactDevices(NSString* text) {
  for (NSString* line in @[ @"(?m)(save cloud: .* from iCloud \\().*(\\))$",
                            @"(?m)(save sync: .+? (?:from|to) ).*?(: copy failed)?$" ])
    text = [text stringByReplacingOccurrencesOfString:line
                                           withString:@"$1another device$2"
                                              options:NSRegularExpressionSearch
                                                range:NSMakeRange(0, text.length)];
  return text;
}

struct ReportInput {
  NSString* appVersion = @"";
  NSString* osVersion = @"";
  NSString* hardware = @"";
  NSString* gameStatus = @"";
  NSArray<NSString*>* modifiedOptions = @[];
  NSString* modsSummary = @"";
  NSString* logTail = @"";
  NSString* homeDirectory = @"";
};

inline NSString* FormatReport(const ReportInput& in) {
  NSMutableString* out = [NSMutableString string];
  [out appendString:@"Liberty Pro Max Diagnostics\n"];
  if (in.appVersion.length) [out appendFormat:@"App: %@\n", in.appVersion];
  if (in.osVersion.length) [out appendFormat:@"macOS: %@\n", in.osVersion];
  if (in.hardware.length) [out appendFormat:@"Hardware: %@\n", in.hardware];
  if (in.gameStatus.length) [out appendFormat:@"Game folder: %@\n", in.gameStatus];
  if (in.modsSummary.length) [out appendFormat:@"Mods: %@\n", in.modsSummary];
  if (in.modifiedOptions.count) {
    [out appendFormat:@"Modified options (%lu):\n", (unsigned long)in.modifiedOptions.count];
    for (NSString* line in in.modifiedOptions) [out appendFormat:@"  %@\n", line];
  } else {
    [out appendString:@"Modified options: none (all defaults)\n"];
  }
  if (in.logTail.length) {
    [out appendString:@"\nRecent gtaiv.log:\n"];
    [out appendString:in.logTail];
    if (![in.logTail hasSuffix:@"\n"]) [out appendString:@"\n"];
  }
  return RedactHomePath(RedactDevices(out), in.homeDirectory);
}

}  // namespace gtaiv::diagnostics
