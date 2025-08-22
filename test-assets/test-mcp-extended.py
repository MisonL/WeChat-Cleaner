import requests
import json
import time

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

def test_concurrent_requests():
    """测试并发请求处理"""
    print("测试并发请求处理...")
    import threading
    
    def make_request(request_id):
        result = send_mcp_request("ping")
        print(f"请求 {request_id} 完成")
    
    threads = []
    for i in range(5):
        thread = threading.Thread(target=make_request, args=(i,))
        threads.append(thread)
        thread.start()
    
    for thread in threads:
        thread.join()
    
    print("并发请求测试完成")
    print()

def test_extended_tools():
    """测试扩展工具"""
    print("=== 测试扩展工具 ===")
    
    # 测试getPerformance
    test_call_tool("getPerformance")
    
    # 测试带参数的clean
    print("测试带参数的clean工具...")
    clean_args = {
        "retentionDays": 45
    }
    test_call_tool("clean", clean_args)
    
    # 测试systemClean
    print("测试systemClean工具...")
    system_clean_args = {
        "cleanTempFiles": True,
        "cleanLogFiles": True
    }
    test_call_tool("systemClean", system_clean_args)

def test_extended_resources():
    """测试扩展资源"""
    print("=== 测试扩展资源 ===")
    
    # 测试performance.json资源
    test_read_resource("file://performance.json")

def main():
    print("开始测试MCP Server扩展功能...")
    print("=" * 50)
    
    # 基本功能测试
    test_initialize()
    test_ping()
    test_list_tools()
    
    # 扩展工具测试
    test_extended_tools()
    
    # 资源测试
    test_list_resources()
    test_extended_resources()
    
    # 并发测试
    test_concurrent_requests()
    
    print("扩展功能测试完成!")

if __name__ == "__main__":
    main()