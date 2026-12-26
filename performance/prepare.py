"""
Preparation for the performance test: registers 2000 users with one vehicle each and saves their
login tokens to users.csv. This is not measured, because hashing the passwords is slow on purpose.

The tokens are valid for 2 hours, so users from an earlier run are used again if they are not too old.
"""
import csv
import os
import time
import uuid
from concurrent.futures import ThreadPoolExecutor

import requests
import urllib3

PARKING = "https://localhost:7174"
USERS = 2000
FILE = os.path.join(os.path.dirname(__file__), "users.csv")

urllib3.disable_warnings()  # development certificate
session = requests.Session()
session.verify = False
session.mount("https://", requests.adapters.HTTPAdapter(pool_maxsize=8))


def create_user(_):
    user = session.post(f"{PARKING}/api/auth/register", json={
        "email": f"{uuid.uuid4()}@example.com", "password": "Test123!", "fullName": "Test User"})
    user.raise_for_status()
    token = user.json()["token"]

    vehicle = session.post(f"{PARKING}/api/vehicles", json={"plateNumber": "NS-123-AB"},
                           headers={"Authorization": "Bearer " + token})
    vehicle.raise_for_status()
    return token, vehicle.json()["id"]


if os.path.exists(FILE) and time.time() - os.path.getmtime(FILE) < 90 * 60:
    print("Users from the earlier run are used")
else:
    with ThreadPoolExecutor(8) as pool:
        users = list(pool.map(create_user, range(USERS)))
    with open(FILE, "w", newline="") as file:
        csv.writer(file).writerows(users)
    print(f"{USERS} users are registered")
