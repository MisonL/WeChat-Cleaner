import requests
import json

# MCP Server地址
MCP_SERVER_URL = "http://localhost:33287/mcp/"

def send_mcp_request(method, params=None):
    """发送MCP请求"""
    request_data = {
        "jsonrpc": "2.0",
        "id": "1",
        "method": method
    }
    
    if params:
        request_data["params"] = params
    
    try:
        response = requests.post(
            MCP_SERVER_URL,
            headers={"Content-Type": "application/json"},
            data=json.dumps(request_data)
        )
        return response.json()
    except Exception as e:
        print(f"请求失败: {e}")
        return None

def test_initialize():
    """测试initialize方法"""
    print("测试initialize方法...")
    params = {
        "protocolVersion": "2024-08-08",
        "capabilities": {},
        "clientInfo": {
            "name": "TestClient",
            "version": "1.0.0"
        }
    }
    result = send_mcp_request("initialize", params)
    print(f"响应: {json.dumps(result, indent=2, ensure_ascii=False)}")
    print()

def test_ping():
    """测试ping方法"""
    print("测试ping方法...")
    result = send_mcp_request("ping")
    print(f"响应: {json.dumps(result, indent=2, ensure_ascii=False)}")
    print()

def test_list_tools():
    """测试listTools方法"""
    print("测试listTools方法...")
    result = send_mcp_request("listTools")
    print(f"响应: {json.dumps(result, indent=2, ensure_ascii=False)}")
    print()

def test_call_tool(tool_name, arguments=None):
    """测试callTool方法"""
    print(f"测试callTool方法 - 调用工具: {tool_name}...")
    params = {
        "name": tool_name
    }
    
    if arguments:
        params["arguments"] = arguments
    
    result = send_mcp_request("callTool", params)
    print(f"响应: {json.dumps(result, indent=2, ensure_ascii=False)}")
    print()
    return result

def test_list_resources():
    """测试listResources方法"""
    print("测试listResources方法...")
    result = send_mcp_request("listResources")
    print(f"响应: {json.dumps(result, indent=2, ensure_ascii=False)}")
    print()

def test_read_resource(uri):
    """测试readResource方法"""
    print(f"测试readResource方法 - 读取资源: {uri}...")
    params = {
        "uri": uri
    }
    result = send_mcp_request("readResource", params)
    print(f"响应: {json.dumps(result, indent=2, ensure_ascii=False)}")
    print()

def test_set_config():
    """测试setConfig工具"""
    print("测试setConfig工具...")
    arguments = {
        "retentionDays": 60,
        "autoCleanupEnabled": True
    }
    result = test_call_tool("setConfig", arguments)
    return result

def test_get_performance():
    """测试getPerformance工具"""
    print("测试getPerformance工具...")
    result = test_call_tool("getPerformance")
    return result

def test_system_clean():
    """测试systemClean工具"""
    print("测试systemClean工具...")
    arguments = {
        "cleanTempFiles": True,
        "cleanLogFiles": True
    }
    result = test_call_tool("systemClean", arguments)
    return result

if __name__ == "__main__":
    print("开始测试MCP Server...")
    print("=" * 50)
    
    # 测试各种MCP方法
    test_initialize()
    test_ping()
    test_list_tools()
    test_call_tool("getStatus")
    test_call_tool("getConfig")
    test_call_tool("getPerformance")
    
    # 测试配置更新
    # test_set_config()
    
    test_list_resources()
    test_read_resource("file://config.json")
    test_read_resource("file://status.json")
    test_read_resource("file://performance.json")
    
    print("测试完成!")