"""
Performance test: 2000 users buy a parking and pay by card at the same time.

The users are already registered (prepare.py). When all of them are ready, they start buying at the same moment.
Each user buys one parking and then stops.

SHARED_CARD=1 -> all users pay with the same card, which has money for only 1000 parkings (special case 8).
"""
import csv
import os
import ssl
import time

import locust.runners
from gevent import spawn_later
from gevent.event import Event
from locust import FastHttpUser, constant, events, task
from locust.exception import StopUser
from locust.runners import MasterRunner, WorkerRunner

PARKING = "https://localhost:7174"
ZONE_ID = "44444444-4444-4444-4444-444444444444"  # Garaza Spens, 1 EUR per hour
MINUTES = 30
SHARED_CARD = os.getenv("SHARED_CARD") == "1"

# The computer is very busy during the test, so the master waits longer for a sign of life from the workers.
locust.runners.HEARTBEAT_LIVENESS = 60


def read_csv(name):
    with open(os.path.join(os.path.dirname(__file__), name)) as file:
        return list(csv.reader(file))


users = read_csv("users.csv")
cards = read_csv("cards.csv")
shared_card = cards.pop()  # the last one

# Locust runs in several processes (workers), because one Python process can use only one processor core.
# The master process counts the users of all workers.
WORKERS = int(os.getenv("LOCUST_WORKERS", "1"))
users_ready = 0
users_done = 0
next_user = 0
start_buying = Event()


@events.init.add_listener
def on_init(environment, **kwargs):
    runner = environment.runner
    if not isinstance(runner, WorkerRunner):
        runner.register_message("user_ready", on_user_ready)
        runner.register_message("user_done", on_user_done)
    if not isinstance(runner, MasterRunner):
        runner.register_message("start_buying", on_start_buying)


def on_user_ready(environment, msg, **kwargs):
    global users_ready
    users_ready += 1
    if users_ready == environment.parsed_options.num_users:
        print(f"All {users_ready} users are ready, they start buying now", flush=True)
        environment.stats.reset_all()
        environment.runner.send_message("start_buying")


def on_start_buying(environment, msg, **kwargs):
    environment.stats.reset_all()
    start_buying.set()


def on_user_done(environment, msg, **kwargs):
    global users_done
    users_done += 1
    if users_done == environment.parsed_options.num_users:
        print("All users are done", flush=True)
        spawn_later(4, environment.runner.quit)  # the workers send their last results every 3 seconds


# One SSL context for all users. By default Locust makes a new one for every user and every service,
# which is so slow that the test measures Locust and not our system.
ssl_context = ssl.SSLContext(ssl.PROTOCOL_TLS_CLIENT)
ssl_context.check_hostname = False
ssl_context.verify_mode = ssl.CERT_NONE  # development certificate


class Buyer(FastHttpUser):
    host = PARKING
    wait_time = constant(0)
    ssl_context_factory = staticmethod(lambda cafile=None: ssl_context)
    connection_timeout = 120
    network_timeout = 120

    def on_start(self):
        global next_user
        # Every worker takes different users and cards, e.g. worker 1 of 4 takes 1, 5, 9...
        number = next_user * WORKERS + getattr(self.environment.runner, "worker_index", 0)
        next_user += 1
        token, self.vehicle_id = users[number]
        self.login = {"Authorization": "Bearer " + token}
        self.card = shared_card if SHARED_CARD else cards[number]

        self.environment.runner.send_message("user_ready")
        start_buying.wait()

    @task
    def buy_parking(self):
        started = time.perf_counter()
        error = None
        try:
            self.pay_by_card()
        except Exception as ex:
            error = ex

        events.request.fire(request_type="TOTAL", name="whole purchase", response_length=0,
                            response_time=(time.perf_counter() - started) * 1000, exception=error)
        self.environment.runner.send_message("user_done")
        raise StopUser()

    def pay_by_card(self):
        # 1. Parking: create the order and click Pay
        response = self.step("POST", f"{PARKING}/api/orders", "1 Parking: create order", headers=self.login,
                             json={"zoneId": ZONE_ID, "vehicleId": self.vehicle_id, "minutes": MINUTES})
        order_id = response.json()["id"]
        response = self.step("POST", f"{PARKING}/api/orders/{order_id}/pay", "2 Parking: pay", headers=self.login)
        checkout_url = response.json()["checkoutUrl"]

        # 2. PSP: open the checkout page and choose the card
        self.step("GET", checkout_url, "3 PSP: checkout page")
        response = self.step("POST", f"{checkout_url}/method", "4 PSP: choose card", data={"method": "CARD"})
        bank_url = response.headers["Location"]
        if "/pay/" not in bank_url:
            raise Exception("PSP didn't get the payment link from the bank")

        # 3. Bank: open the form and pay
        self.step("GET", bank_url, "5 Bank: card form")
        number, holder, expiry, cvv = self.card
        response = self.step("POST", bank_url, "6 Bank: pay", data={
            "cardNumber": number, "holderName": holder, "expiry": expiry, "cvv": cvv})
        paid = "Payment successful" in response.text
        if not paid and not (SHARED_CARD and "not enough money" in response.text):
            raise Exception("Bank refused the payment")

        # 4. Back through the PSP, and Parking has to show the final status
        payment_id = bank_url.split("/")[-1]
        psp = checkout_url.split("/checkout/")[0]
        self.step("GET", f"{psp}/checkout/return/{payment_id}", "7 PSP: return to shop")

        expected = "PAID" if paid else "FAILED"
        for _ in range(5):
            response = self.step("GET", f"{PARKING}/api/orders/{order_id}", "8 Parking: order status", headers=self.login)
            if response.json()["status"] == expected:
                return
            time.sleep(2)
        raise Exception(f"Order is {response.json()['status']}, expected {expected}")

    def step(self, method, url, name, **kwargs):
        response = self.client.request(method, url, name=name, allow_redirects=False, **kwargs)
        if response.status_code not in (200, 302):
            raise Exception(f"{name}: status {response.status_code} {response.error or ''}")
        return response
