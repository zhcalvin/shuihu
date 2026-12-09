// Taptic Engine impacts for hit feel. Called from Haptics.cs via DllImport("__Internal").
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *gGenerators[3];

static UIImpactFeedbackGenerator *ShuihuGenerator(int style)
{
    if (style < 0 || style > 2) style = 1;
    if (gGenerators[style] == nil)
    {
        UIImpactFeedbackStyle s = style == 0 ? UIImpactFeedbackStyleLight
                                : style == 1 ? UIImpactFeedbackStyleMedium
                                             : UIImpactFeedbackStyleHeavy;
        gGenerators[style] = [[UIImpactFeedbackGenerator alloc] initWithStyle:s];
        [gGenerators[style] prepare];
    }
    return gGenerators[style];
}

extern "C" void ShuihuHaptics_Impact(int style)
{
    UIImpactFeedbackGenerator *g = ShuihuGenerator(style);
    [g impactOccurred];
    [g prepare]; // keep the engine warm so the next hit has no latency
}
