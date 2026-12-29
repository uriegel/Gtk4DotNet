#include "include/cef_app.h"

extern "C" {

__attribute__((visibility("default")))
bool cefgtk_initialize(int argc, char** argv)
{
    CefMainArgs main_args(argc, argv);

    CefSettings settings;
    settings.no_sandbox = true;
    settings.multi_threaded_message_loop = true;
    settings.windowless_rendering_enabled = true;

    return CefInitialize(
        main_args,
        settings,
        nullptr,
        nullptr
    );
}

__attribute__((visibility("default")))
void cefgtk_shutdown()
{
    CefShutdown();
}

}