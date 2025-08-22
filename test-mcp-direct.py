import requests
import json

def test_mcp_server():
    url = "http://localhost:33287/mcp/"
    
    # 测试ping方法
    print("测试ping方法...")
    ping_request = {
        "jsonrpc": "2.0",
        "id": "1",
        "method": "ping"
    }
    
    try:
        response = requests.post(url, json=ping_request)
        print(f"Ping响应状态码: {response.status_code}")
        print(f"Ping响应内容: {response.text}")
    except Exception as e:
        print(f"Ping请求失败: {e}")
    
    # 测试initialize方法
    print("\n测试initialize方法...")
    initialize_request = {
        "jsonrpc": "2.0",
        "id": "2",
        "method": "initialize",
        "params": {
            "protocolVersion": "2024-08-08",
            "capabilities": {},
            "clientInfo": {
                "name": "TestClient",
                "version": "1.0.0"
            }
        }
    }
    
    try:
        response = requests.post(url, json=initialize_request)
        print(f"Initialize响应状态码: {response.status_code}")
        print(f"Initialize响应内容: {response.text}")
    except Exception as e:
        print(f"Initialize请求失败: {e}")

if __name__ == "__main__":
    test_mcp_server()