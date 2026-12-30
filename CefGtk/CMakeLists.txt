cmake_minimum_required(VERSION 3.21)

project(CefGtk LANGUAGES CXX)

set(CMAKE_CXX_STANDARD 20)
set(CMAKE_CXX_STANDARD_REQUIRED ON)

set(CEF_ROOT
    "$ENV{HOME}/Downloads/cef_binary_158.0.7+g8900448+chromium-158.0.8127.108_linux64"
)

add_library(cefgtk SHARED
    cefgtk.cpp
)

target_include_directories(cefgtk PRIVATE
    "${CEF_ROOT}"
    "${CEF_ROOT}/include"
)

target_link_libraries(cefgtk PRIVATE
    "${CEF_ROOT}/build/libcef_dll_wrapper/libcef_dll_wrapper.a"
    "${CEF_ROOT}/Release/libcef.so"
    dl
    pthread
)

target_compile_definitions(cefgtk PRIVATE
    WRAPPING_CEF_SHARED
)

set_target_properties(cefgtk PROPERTIES
    BUILD_RPATH "${CEF_ROOT}/Release"
    INSTALL_RPATH "${CEF_ROOT}/Release"
)

add_executable(cefgtk_subprocess
    cefgtk_subprocess.cpp
)

target_include_directories(cefgtk_subprocess PRIVATE
    "${CEF_ROOT}"
    "${CEF_ROOT}/include"
)

target_link_libraries(cefgtk_subprocess PRIVATE
    "${CEF_ROOT}/build/libcef_dll_wrapper/libcef_dll_wrapper.a"
    "${CEF_ROOT}/Release/libcef.so"
    dl
    pthread
)

target_compile_definitions(cefgtk_subprocess PRIVATE
    WRAPPING_CEF_SHARED
)

set_target_properties(cefgtk_subprocess PROPERTIES
    BUILD_RPATH "${CEF_ROOT}/Release"
    INSTALL_RPATH "${CEF_ROOT}/Release"
)