"""AI du doan rui ro: hoi quy logistic huan luyen tren du lieu gia lap, phuc vu qua REST."""
import json, math, random
from http.server import BaseHTTPRequestHandler, HTTPServer

def feat(gap, c):
    g = max(gap, 1)
    return [1, c / g, c * c / (16 * g), 1 / g]

def prob(w, x):
    return 1 / (1 + math.exp(-max(-30, min(30, sum(a * b for a, b in zip(w, x))))))

def train():
    random.seed(1)
    w, data = [0.0] * 4, []
    for _ in range(3000):
        gap, c = random.uniform(1, 100), random.uniform(0, 30)
        data.append((feat(gap, c), gap < c + c * c / 16))  # khong kip dung
    for _ in range(60):
        for x, y in data:
            e = y - prob(w, x)
            w = [a + 0.05 * e * b for a, b in zip(w, x)]
    return w

W = train()

class Handler(BaseHTTPRequestHandler):
    def do_POST(self):
        q = json.loads(self.rfile.read(int(self.headers["Content-Length"])))
        gap, c = q["gap"], q["closing"]
        risk = prob(W, feat(gap, c)) if c > 0.1 and gap < 100 else 0
        out = json.dumps({"riskScore": risk, "ttc": gap / c if c > 0.1 else 999,
                          "warningLevel": 2 if risk > 0.8 else 1 if risk > 0.4 else 0}).encode()
        self.send_response(200)
        self.send_header("Content-Length", str(len(out)))
        self.end_headers()
        self.wfile.write(out)

    def log_message(self, *a):
        pass

if __name__ == "__main__":
    HTTPServer(("127.0.0.1", 8765), Handler).serve_forever()
