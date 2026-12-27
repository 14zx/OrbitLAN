#define _WIN32_WINNT 0x0A00
#define WIN32_LEAN_AND_MEAN
#include <winsock2.h>
#include <windows.h>
#include <ws2tcpip.h>
#include <shellapi.h>
#include <initguid.h>
#include <fwpmu.h>
#include <iphlpapi.h>
#include <shlobj.h>
#include <knownfolders.h>
#include <string>
#pragma comment(lib,"fwpuclnt.lib")
#pragma comment(lib,"iphlpapi.lib")
#pragma comment(lib,"shell32.lib")
#pragma comment(lib,"ole32.lib")

// This helper can only restrict the bundled engine. No allow rules or persistent objects.
static DWORD restrictEngine(HANDLE engine, NET_LUID luid, FWP_BYTE_BLOB* app) {
    FWPM_FILTER_CONDITION0 match[3]{};
    match[0].fieldKey = FWPM_CONDITION_ALE_APP_ID;
    match[0].matchType = FWP_MATCH_EQUAL;
    match[0].conditionValue.type = FWP_BYTE_BLOB_TYPE;
    match[0].conditionValue.byteBlob = app;
    match[1].fieldKey = FWPM_CONDITION_IP_LOCAL_INTERFACE;
    match[1].matchType = FWP_MATCH_NOT_EQUAL;
    match[1].conditionValue.type = FWP_UINT64;
    match[1].conditionValue.uint64 = &luid.Value;
    match[2].fieldKey = FWPM_CONDITION_FLAGS;
    match[2].matchType = FWP_MATCH_FLAGS_NONE_SET;
    match[2].conditionValue.type = FWP_UINT32;
    match[2].conditionValue.uint32 = FWP_CONDITION_FLAG_IS_LOOPBACK;
    DWORD err = FwpmTransactionBegin0(engine,0);
    if(err) return err;
    for(auto layer : {FWPM_LAYER_ALE_AUTH_CONNECT_V4,FWPM_LAYER_ALE_AUTH_CONNECT_V6,
                      FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V4,FWPM_LAYER_ALE_AUTH_RECV_ACCEPT_V6}){
        FWPM_FILTER0 filter{};
        wchar_t label[]=L"Orbit LAN - selected adapter only";
        filter.displayData.name=label;
        filter.layerKey=layer;
        filter.subLayerKey=FWPM_SUBLAYER_UNIVERSAL;
        filter.action.type=FWP_ACTION_BLOCK;
        filter.weight.type=FWP_EMPTY;
        filter.numFilterConditions=3;
        filter.filterCondition=match;
        err=FwpmFilterAdd0(engine,&filter,nullptr,nullptr);
        if(err){FwpmTransactionAbort0(engine);return err;}
    }
    return FwpmTransactionCommit0(engine);
}
int WINAPI wWinMain(HINSTANCE,HINSTANCE,PWSTR,int){
    int argc=0;
    auto argv=CommandLineToArgvW(GetCommandLineW(),&argc);
    if(!argv||argc!=5||wcslen(argv[3])!=32||wcsspn(argv[3],L"0123456789abcdef")!=32)return ERROR_INVALID_PARAMETER;
    GUID guid{};
    NET_LUID luid{};
    if(FAILED(CLSIDFromString(argv[2],&guid))||ConvertInterfaceGuidToLuid(&guid,&luid))return ERROR_BAD_DEVICE;
    MIB_IF_ROW2 row{};
    row.InterfaceLuid=luid;
    if(GetIfEntry2(&row)||row.OperStatus!=IfOperStatusUp||row.Type==IF_TYPE_SOFTWARE_LOOPBACK)return ERROR_NOT_CONNECTED;
    auto parent=OpenProcess(SYNCHRONIZE,FALSE,wcstoul(argv[1],nullptr,10));
    std::wstring prefix=std::wstring(L"Local\\OrbitLAN-")+argv[3];
    auto ready=OpenEventW(EVENT_MODIFY_STATE,FALSE,(prefix+L"-ready").c_str());
    auto stop=OpenEventW(SYNCHRONIZE,FALSE,(prefix+L"-stop").c_str());
    if(!parent||!ready||!stop)return ERROR_INVALID_HANDLE;
    PWSTR local=nullptr;
    if(FAILED(SHGetKnownFolderPath(FOLDERID_LocalAppData,0,nullptr,&local)))return ERROR_PATH_NOT_FOUND;
    std::wstring path=std::wstring(local)+L"\\OrbitLAN\\4.0.0-roster\\porthole.exe";
    CoTaskMemFree(local);if(_wcsicmp(path.c_str(),argv[4]))return ERROR_BAD_PATHNAME;
    FWP_BYTE_BLOB* app=nullptr;
    DWORD err=FwpmGetAppIdFromFileName0(path.c_str(),&app);
    if(err)return err;
    FWPM_SESSION0 session{};
    session.flags=FWPM_SESSION_FLAG_DYNAMIC;
    HANDLE engine=nullptr;
    err=FwpmEngineOpen0(nullptr,RPC_C_AUTHN_WINNT,nullptr,&session,&engine);
    if(err)return err;
    err=restrictEngine(engine,luid,app);
    FwpmFreeMemory0((void**)&app);
    if(!err&&SetEvent(ready)){
        HANDLE ends[]={parent,stop};
        WaitForMultipleObjects(2,ends,FALSE,INFINITE);
    }
    FwpmEngineClose0(engine);
    return err;
}


