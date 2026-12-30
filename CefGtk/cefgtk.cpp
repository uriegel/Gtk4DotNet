#include "include/cef_app.h"
#include "include/cef_client.h"
#include "include/cef_render_handler.h"
#include "include/cef_browser.h"
#include "include/wrapper/cef_helpers.h"
#include <cstring>
#include <cstdint>

#include <mutex>
#include <vector>

class RenderHandler : public CefRenderHandler
{
public:
    RenderHandler(int width, int height)
        : width_(width), height_(height)
    { }

    void GetViewRect(
        CefRefPtr<CefBrowser> browser,
        CefRect& rect) override
    {
        std::lock_guard<std::mutex> lock(sizeMutex_);
        rect = CefRect(0, 0, width_, height_);
    }

    void OnPaint(
        CefRefPtr<CefBrowser> browser,
        PaintElementType type,
        const RectList& dirtyRects,
        const void* buffer,
        int width,
        int height) override
    {
        static int paintCount = 0;

        if (++paintCount <= 10)
        {
            fprintf(stderr,
                "CEF OnPaint: %d x %d, type=%d\n",
                width, height, type);
        }


        if (type != PET_VIEW)
            return;

        std::lock_guard<std::mutex> lock(imageMutex_);

        imageWidth_ = width;
        imageHeight_ = height;

        const size_t size =
            static_cast<size_t>(width) *
            static_cast<size_t>(height) * 4;

        imageBuffer_.resize(size);

        std::memcpy(imageBuffer_.data(), buffer, size);

        hasNewFrame_ = true;    
    }

    void SetSize(int width, int height)
    {
        std::lock_guard<std::mutex> lock(sizeMutex_);
        width_ = width;
        height_ = height;
    }

private:
    int width_;
    int height_;
    std::mutex sizeMutex_;
public:
    std::mutex imageMutex_;
    std::vector<uint8_t> imageBuffer_;
    int imageWidth_ = 0;
    int imageHeight_ = 0;
    bool hasNewFrame_ = false;

    IMPLEMENT_REFCOUNTING(RenderHandler);
};

class BrowserClient : public CefClient
{
public:
    explicit BrowserClient(CefRefPtr<RenderHandler> renderHandler)
        : renderHandler_(renderHandler)
    {
    }

    CefRefPtr<CefRenderHandler> GetRenderHandler() override
    {
        return renderHandler_;
    }

private:
    CefRefPtr<RenderHandler> renderHandler_;

    IMPLEMENT_REFCOUNTING(BrowserClient);
};

CefRefPtr<RenderHandler> g_renderHandler;
CefRefPtr<BrowserClient> g_browserClient;

extern "C" {

__attribute__((visibility("default")))
bool cefgtk_initialize(int argc, char** argv)
{
    CefMainArgs main_args(argc, argv);

    CefSettings settings;

    CefString(&settings.root_cache_path) = "/home/uwe/.cache/HelloCef/CEF";

    CefString(&settings.browser_subprocess_path) =
        "/mnt/Home/Projekte/Gtk4DotNet/CefGtk/build/cefgtk_subprocess";

    CefString(&settings.resources_dir_path) =
        "/home/uwe/Downloads/cef_binary_158.0.7+g8900448+chromium-158.0.8127.108_linux64/Resources";

    CefString(&settings.locales_dir_path) =
        "/home/uwe/Downloads/cef_binary_158.0.7+g8900448+chromium-158.0.8127.108_linux64/Resources/locales";

    settings.no_sandbox = true;
    settings.multi_threaded_message_loop = true;
    settings.windowless_rendering_enabled = true;

    fprintf(stderr, "Before CefInitialize\n");
    fflush(stderr);

    bool result = CefInitialize(
        main_args,
        settings,
        nullptr,
        nullptr
    );

    fprintf(stderr, "After CefInitialize: %d\n", result);
    fflush(stderr);

    return result;
}

__attribute__((visibility("default")))
bool cefgtk_create_browser(int width, int height, const char* url)
{
    g_renderHandler  = new RenderHandler(width, height);
    g_browserClient = new BrowserClient(g_renderHandler);

    CefWindowInfo windowInfo;
    windowInfo.SetAsWindowless(0);

    CefBrowserSettings browserSettings;

    return CefBrowserHost::CreateBrowser(
        windowInfo,
        g_browserClient,
        url,
        browserSettings,
        nullptr,
        nullptr
    );
}

__attribute__((visibility("default")))
int cefgtk_copy_frame(
    uint8_t* destination,
    int capacity,
    int* width,
    int* height)
{
    fprintf(stderr, "CopyFrame: entered\n");

    if (!g_renderHandler)
        return 0;

    std::lock_guard<std::mutex> lock(g_renderHandler->imageMutex_);

    fprintf(stderr, "CopyFrame: lock acquired\n");

    if (!g_renderHandler->hasNewFrame_)
    {
        fprintf(stderr, "CopyFrame: no new frame\n");
        return 0;
    }

    fprintf(stderr, "CopyFrame: frame available\n");

    const int frameWidth = g_renderHandler->imageWidth_;
    const int frameHeight = g_renderHandler->imageHeight_;

    const size_t required =
        static_cast<size_t>(frameWidth) *
        static_cast<size_t>(frameHeight) * 4;

    if (!destination || capacity < required)
        return 0;

    fprintf(stderr, "CopyFrame: dimensions %d x %d\n",
        frameWidth, frameHeight);

    fprintf(stderr, "CopyFrame: buffer size %zu\n",
        g_renderHandler->imageBuffer_.size());

    fprintf(stderr, "CopyFrame: destination %p, capacity %d\n",
        destination, capacity);

    fprintf(stderr, "CopyFrame: before memcpy\n");        

    std::memcpy(
        destination,
        g_renderHandler->imageBuffer_.data(),
        required
    );

    fprintf(stderr, "CopyFrame: after memcpy\n");

    *width = frameWidth;
    *height = frameHeight;

    g_renderHandler->hasNewFrame_ = false;

    return static_cast<int>(required);
}

__attribute__((visibility("default")))
void cefgtk_shutdown()
{
    CefShutdown();
}

}