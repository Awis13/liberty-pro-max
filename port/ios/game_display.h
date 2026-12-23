#pragma once
#import <UIKit/UIKit.h>
#import <QuartzCore/CAMetalLayer.h>

// A mirror-only receiver can be present without a dedicated UIKit scene.
// The built-in display of the current window need not be mainScreen.
#pragma clang diagnostic push
#pragma clang diagnostic ignored "-Wdeprecated-declarations"
static inline bool LPMHasMirror(UIScreen* local) {
  for (UIScreen* screen in UIScreen.screens) {
    if (screen != local && screen.mirroredScreen && screen.mirroredScreen != screen) return true;
  }
  return false;
}
static inline void LPMWatchScreens(id observer, SEL action) {
  NSNotificationCenter* center = NSNotificationCenter.defaultCenter;
  for (NSNotificationName name in @[UIScreenDidConnectNotification, UIScreenDidDisconnectNotification,
                                   UIScreenModeDidChangeNotification, UIScreenCapturedDidChangeNotification,
                                   UIApplicationDidBecomeActiveNotification, UISceneDidActivateNotification]) {
    if (action) [center addObserver:observer selector:action name:name object:nil];
    else [center removeObserver:observer name:name object:nil];
  }
}
#pragma clang diagnostic pop

// One retained snapshot per present. UIKit owns the views on the main thread.
@interface LPMTVOutput : NSObject
@property(nonatomic, strong) CAMetalLayer* layer;
@property(nonatomic) NSInteger refresh;
@end

__attribute__((visibility("default")))
@interface LPMGameDisplay : NSObject
@property(atomic, strong, readonly) LPMTVOutput* output;
#if __has_include(<UIKit/UISceneAccessory.h>)
+ (UISceneAccessoryRegistration*)probeOn:(UIViewController*)owner API_AVAILABLE(ios(27.0));
#endif
- (void)startWithLayer:(CAMetalLayer*)layer;
- (void)stop;
@end
