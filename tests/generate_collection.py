import json
import base64
from pathlib import Path

root = Path(__file__).resolve().parent

collection = {
    "info": {
        "name": "MobileStore - Automated API Tests",
        "description": "Automated CRUD, JWT and integration tests.",
        "schema": "https://schema.getpostman.com/json/collection/v2.1.0/collection.json"
    },
    "variable": [
        {"key": "usersUrl", "value": "http://localhost:5001"},
        {"key": "itemsUrl", "value": "http://localhost:5002"},
        {"key": "ordersUrl", "value": "http://localhost:5003"},
        {"key": "adminEmail", "value": ""},
        {"key": "adminPassword", "value": ""},
        {"key": "testPassword", "value": "Test@123456"}
    ],
    "item": []
}

def folder(name):
    group = {"name": name, "item": []}
    collection["item"].append(group)
    return group["item"]

def add(group, name, method, url, status,
        body=None, token=None, checks=None,
        before=None, upload=False):

    headers = []
    request = {
        "method": method,
        "header": headers,
        "url": url
    }

    if token:
        headers.append({
            "key": "Authorization",
            "value": "Bearer {{" + token + "}}"
        })

    if body is not None:
        headers.append({
            "key": "Content-Type",
            "value": "application/json"
        })
        request["body"] = {
            "mode": "raw",
            "raw": json.dumps(body),
            "options": {"raw": {"language": "json"}}
        }

    if upload:
        request["body"] = {
            "mode": "formdata",
            "formdata": [
                {
                    "key": "file",
                    "type": "file",
                    "src": "test-phone.png"
                }
            ]
        }

    script = [
        f'pm.test("HTTP {status}", function () {{',
        f'    pm.response.to.have.status({status});',
        '});'
    ]

    script.extend(checks or [])

    events = [{
        "listen": "test",
        "script": {"type": "text/javascript", "exec": script}
    }]

    if before:
        events.insert(0, {
            "listen": "prerequest",
            "script": {"type": "text/javascript", "exec": before}
        })

    group.append({
        "name": name,
        "request": request,
        "event": events
    })

U = "{{usersUrl}}"
I = "{{itemsUrl}}"
O = "{{ordersUrl}}"

admin = "adminToken"
customer = "customerToken"

users = folder("01 - Users Service")

add(users, "Unauthorized Users Access", "GET",
    U + "/api/users", 401)

add(users, "Admin Login", "POST",
    U + "/api/auth/login", 200,
    body={
        "email": "{{adminEmail}}",
        "password": "{{adminPassword}}"
    },
    checks=[
        'pm.test("Admin role", () => pm.expect(pm.response.json().role).to.eql("Admin"));',
        'pm.test("JWT received", () => pm.expect(pm.response.json().token).to.be.a("string").and.not.empty);',
        'pm.collectionVariables.set("adminToken", pm.response.json().token);'
    ])

add(users, "Register Customer", "POST",
    U + "/api/auth/register", 201,
    before=[
        'pm.collectionVariables.set("customerEmail", "customer-" + Date.now() + "@example.com");',
        'pm.collectionVariables.set("crudEmail", "crud-" + Date.now() + "@example.com");'
    ],
    body={
        "fullName": "Automated Customer",
        "email": "{{customerEmail}}",
        "password": "{{testPassword}}",
        "phoneNumber": "0551234567"
    },
    checks=[
        'pm.test("Customer role", () => pm.expect(pm.response.json().role).to.eql("Customer"));'
    ])

add(users, "Customer Login", "POST",
    U + "/api/auth/login", 200,
    body={
        "email": "{{customerEmail}}",
        "password": "{{testPassword}}"
    },
    checks=[
        'pm.test("Customer JWT received", () => pm.expect(pm.response.json().token).to.be.a("string").and.not.empty);',
        'pm.collectionVariables.set("customerToken", pm.response.json().token);',
        'pm.collectionVariables.set("customerId", pm.response.json().id);'
    ])

add(users, "Customer Forbidden", "GET",
    U + "/api/users", 403, token=customer)

add(users, "Admin Creates User", "POST",
    U + "/api/users", 201,
    token=admin,
    body={
        "fullName": "CRUD Test",
        "email": "{{crudEmail}}",
        "password": "{{testPassword}}",
        "phoneNumber": "0551234567"
    },
    checks=[
        'pm.collectionVariables.set("userId", pm.response.json().id);',
        'pm.test("Password hash hidden", () => pm.expect(pm.response.json()).not.to.have.property("passwordHash"));'
    ])

add(users, "Get All Users", "GET",
    U + "/api/users", 200, token=admin)

add(users, "Get User Details", "GET",
    U + "/api/users/{{userId}}", 200,
    token=admin)

add(users, "Update User", "PUT",
    U + "/api/users/{{userId}}", 204,
    token=admin,
    body={
        "fullName": "Updated Test User",
        "email": "{{crudEmail}}",
        "phoneNumber": "0559876543"
    })

add(users, "Verify User Update", "GET",
    U + "/api/users/{{userId}}", 200,
    token=admin,
    checks=[
        'pm.test("Name updated", () => pm.expect(pm.response.json().fullName).to.eql("Updated Test User"));'
    ])

add(users, "Delete User", "DELETE",
    U + "/api/users/{{userId}}", 204,
    token=admin)

add(users, "Verify User Deletion", "GET",
    U + "/api/users/{{userId}}", 404,
    token=admin)

items = folder("02 - Items Service")

product = {
    "name": "Test Smartphone",
    "brand": "MobileStore",
    "description": "Automated testing product",
    "price": 1000,
    "stockQuantity": 20
}

add(items, "Create Item", "POST",
    I + "/api/items", 201,
    token=admin, body=product,
    checks=[
        'pm.collectionVariables.set("itemId", pm.response.json().id);'
    ])

add(items, "List Products", "GET",
    I + "/api/items", 200)

add(items, "Get Product Details", "GET",
    I + "/api/items/{{itemId}}", 200)

add(items, "Update Product", "PUT",
    I + "/api/items/{{itemId}}", 204,
    token=admin,
    body={**product, "price": 900, "stockQuantity": 15})

add(items, "Verify Product Update", "GET",
    I + "/api/items/{{itemId}}", 200,
    checks=[
        'pm.test("Price updated", () => pm.expect(pm.response.json().price).to.eql(900));',
        'pm.test("Stock updated", () => pm.expect(pm.response.json().stockQuantity).to.eql(15));'
    ])

add(items, "Upload Product Image", "POST",
    I + "/api/items/{{itemId}}/image", 200,
    token=admin, upload=True,
    checks=[
        'pm.collectionVariables.set("imageUrl", pm.response.json().imageUrl);'
    ])

add(items, "Retrieve Product Image", "GET",
    I + "{{imageUrl}}", 200,
    checks=[
        'pm.test("PNG image returned", () => pm.expect(pm.response.headers.get("Content-Type")).to.include("image/png"));'
    ])

add(items, "Customer Cannot Delete Product", "DELETE",
    I + "/api/items/{{itemId}}", 403,
    token=customer)

add(items, "Unauthorized Product Deletion", "DELETE",
    I + "/api/items/{{itemId}}", 401)

add(items, "Create Temporary Product", "POST",
    I + "/api/items", 201,
    token=admin, body=product,
    checks=[
        'pm.collectionVariables.set("tempItemId", pm.response.json().id);'
    ])

add(items, "Delete Temporary Product", "DELETE",
    I + "/api/items/{{tempItemId}}", 204,
    token=admin)

add(items, "Verify Product Deletion", "GET",
    I + "/api/items/{{tempItemId}}", 404)

orders = folder("03 - Orders and Integration")

add(orders, "Unauthorized Orders Access", "GET",
    O + "/api/orders", 401)

add(orders, "Create Order", "POST",
    O + "/api/orders", 201,
    token=customer,
    body={"itemId": "{{itemId}}", "quantity": 2},
    checks=[
        'pm.collectionVariables.set("orderId", pm.response.json().id);',
        'pm.test("Correct total", () => pm.expect(pm.response.json().totalPrice).to.eql(1800));',
        'pm.test("Pending status", () => pm.expect(pm.response.json().status).to.eql("Pending"));'
    ])

add(orders, "Get All Orders", "GET",
    O + "/api/orders", 200, token=customer)

add(orders, "Get Order Details", "GET",
    O + "/api/orders/{{orderId}}", 200,
    token=customer)

add(orders, "Update Order Quantity", "PUT",
    O + "/api/orders/{{orderId}}", 204,
    token=customer, body={"quantity": 3})

add(orders, "Verify Updated Total", "GET",
    O + "/api/orders/{{orderId}}", 200,
    token=customer,
    checks=[
        'pm.test("Quantity is 3", () => pm.expect(pm.response.json().quantity).to.eql(3));',
        'pm.test("Total is 2700", () => pm.expect(pm.response.json().totalPrice).to.eql(2700));'
    ])

add(orders, "Buy Product", "POST",
    O + "/api/orders/{{orderId}}/buy", 200,
    token=customer,
    checks=[
        'pm.test("Purchased status", () => pm.expect(pm.response.json().status).to.eql("Purchased"));'
    ])

add(orders, "Verify Stock Deduction", "GET",
    I + "/api/items/{{itemId}}", 200,
    checks=[
        'pm.test("Stock reduced to 12", () => pm.expect(pm.response.json().stockQuantity).to.eql(12));'
    ])

add(orders, "Repeat Same Purchase", "POST",
    O + "/api/orders/{{orderId}}/buy", 200,
    token=customer)

add(orders, "Verify No Duplicate Deduction", "GET",
    I + "/api/items/{{itemId}}", 200,
    checks=[
        'pm.test("Stock remains 12", () => pm.expect(pm.response.json().stockQuantity).to.eql(12));'
    ])

add(orders, "Insufficient Stock", "POST",
    O + "/api/orders", 409,
    token=customer,
    body={"itemId": "{{itemId}}", "quantity": 50})

add(orders, "Cannot Update Purchased Order", "PUT",
    O + "/api/orders/{{orderId}}", 409,
    token=customer, body={"quantity": 5})

add(orders, "Cannot Delete Purchased Order", "DELETE",
    O + "/api/orders/{{orderId}}", 409,
    token=customer)

add(orders, "Create Temporary Order", "POST",
    O + "/api/orders", 201,
    token=customer,
    body={"itemId": "{{itemId}}", "quantity": 1},
    checks=[
        'pm.collectionVariables.set("tempOrderId", pm.response.json().id);'
    ])

add(orders, "Delete Pending Order", "DELETE",
    O + "/api/orders/{{tempOrderId}}", 204,
    token=customer)

add(orders, "Verify Order Deletion", "GET",
    O + "/api/orders/{{tempOrderId}}", 404,
    token=customer)

path = root / "MobileStore.postman_collection.json"
path.write_text(json.dumps(collection, indent=2))

(root / "test-phone.png").write_bytes(base64.b64decode(
    "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAQAAAC1HAwCAAAAC0lEQVR42mP8/x8AAwMCAO+jP1sAAAAASUVORK5CYII="
))

count = sum(len(group["item"]) for group in collection["item"])

print("Postman Collection created successfully")
print(f"Total API requests: {count}")
print("Test image created successfully")
