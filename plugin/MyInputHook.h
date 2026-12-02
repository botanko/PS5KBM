/*
 * Minimal copy of the MyInput plugin API declarations.
 *
 * MyInput is Copyright (c) 2023 thisismypassport and is distributed under
 * the MIT License. Only the small ABI surface needed by the mouseaim plugin
 * is reproduced here so the plugin can be built without the MyInput source
 * tree. See https://github.com/thisismypassport/myinput
 */
#pragma once
#include <cstdint>

struct MyInputHook_KeyInfo {
    int Flags;
    bool Down;
    unsigned long Time;
    double Strength;
    const char *Data;
};

enum MyInputHook_KeyFlags {
    MyInputHook_KeyFlag_Has_Data = 0x1,
};

extern "C" {
typedef void (*MyInputHook_LogFn)(const char *data, intptr_t size, char level);
typedef void (*MyInputHook_PostInDllThreadFn)(void (*cb)(void *data), void *data);
typedef void *(*MyInputHook_RegisterCustomKeyFn)(const char *name, void (*cb)(const MyInputHook_KeyInfo *info, void *data), void *data);
typedef void (*MyInputHook_UpdateCustomKeyFn)(void *customKeyObj, const MyInputHook_KeyInfo *info);
typedef void *(*MyInputHook_RegisterCustomVarFn)(const char *name, void (*cb)(const char *value, void *data), void *data);
typedef void *(*MyInputHook_RegisterConfigCallbackFn)(void (*cb)(bool after, void *data), void *data);
typedef void (*MyInputHook_WaitInitFn)(void);
}
