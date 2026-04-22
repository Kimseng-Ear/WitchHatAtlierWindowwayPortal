import cv2
import mediapipe as mp
import socket
import json
import numpy as np
import time
from collections import deque

# --- CONFIGURATION ---
HOST = "127.0.0.1"
PORT = 5005
WIDTH, HEIGHT = 1280, 720

# --- MEDIAPIPE ---
mp_hands = mp.solutions.hands
hands = mp_hands.Hands(min_detection_confidence=0.8, min_tracking_confidence=0.8)

# --- ADVANCED GESTURE DATA ---
path_points = deque(maxlen=40)
prev_rotation = 0
rotation_velocity = 0

def calculate_circularity(points):
    if len(points) < 20: return 0.0
    pts = np.array(points)
    center = np.mean(pts, axis=0)
    dists = np.linalg.norm(pts - center, axis=1)
    avg_dist = np.mean(dists)
    if avg_dist == 0: return 0
    # Stability = inverse of variance in radius
    variance = np.var(dists)
    stability = 1.0 / (1.0 + variance * 100)
    return float(stability)

def get_twist_type(velocity):
    # Mapping: Clockwise -> Fire, Counter-Clockwise -> Ice, Fast -> Chaos
    abs_v = abs(velocity)
    if abs_v > 5.0: return "chaos"
    if velocity > 0.5: return "fire"
    if velocity < -0.5: return "ice"
    return "normal"

def is_pinching(lm):
    d = np.linalg.norm(np.array([lm[4].x, lm[4].y]) - np.array([lm[8].x, lm[8].y]))
    return d < 0.05

server_socket = socket.socket(socket.AF_INET, socket.SOCK_STREAM)
server_socket.setsockopt(socket.SOL_SOCKET, socket.SO_REUSEADDR, 1)
server_socket.bind((HOST, PORT))
server_socket.listen(1)
server_socket.settimeout(0.1)

client_socket = None

def main():
    global client_socket, prev_rotation, rotation_velocity
    cap = cv2.VideoCapture(0)
    connected = False
    last_time = time.time()

    while cap.isOpened():
        success, image = cap.read()
        if not success: continue

        dt = time.time() - last_time
        last_time = time.time()

        if not connected:
            try:
                client_socket, _ = server_socket.accept()
                connected = True
            except: pass

        image = cv2.flip(image, 1)
        results = hands.process(cv2.cvtColor(image, cv2.COLOR_BGR2RGB))

        output = {
            "gesture": "none",
            "hands": 0,
            "right_hand_pos": [0.5, 0.5],
            "hand_distance": 0.0,
            "rotation": 0.0,
            "rotation_velocity": 0.0,
            "dimension": "normal",
            "stability": 1.0,
            "confidence": 0.0
        }

        if results.multi_hand_landmarks:
            output["hands"] = len(results.multi_hand_landmarks)
            hands_decoded = []
            
            for i, hl in enumerate(results.multi_hand_landmarks):
                label = results.multi_handedness[i].classification[0].label
                lm = hl.landmark
                
                # Pivot
                pos = [(lm[0].x + lm[9].x)/2, (lm[0].y + lm[9].y)/2]
                hands_decoded.append({"label": label, "pos": pos, "lm": lm})

                if label == "Right":
                    output["right_hand_pos"] = [round(pos[0], 3), round(pos[1], 3)]
                    path_points.append([lm[8].x, lm[8].y])
                    
                    # Twist logic
                    # Using angle of vector from wrist(0) to middle base(9)
                    curr_rot = np.arctan2(lm[9].y - lm[0].y, lm[9].x - lm[0].x)
                    rotation_velocity = (curr_rot - prev_rotation) / dt
                    prev_rotation = curr_rot
                    
                    output["rotation"] = round(float(curr_rot), 3)
                    output["rotation_velocity"] = round(float(rotation_velocity), 3)
                    output["dimension"] = get_twist_type(rotation_velocity)
                    
                    if is_pinching(lm): output["gesture"] = "pinch"

            # Circle / Stability
            stability = calculate_circularity(list(path_points))
            output["stability"] = round(stability, 3)
            
            if stability > 0.6 and len(path_points) > 25:
                output["gesture"] = "circle"
                # path_points.clear() # Maybe don't clear immediately to allow continuous detect

            # Distance for scaling
            if len(hands_decoded) == 2:
                dist = np.linalg.norm(np.array(hands_decoded[0]["pos"]) - np.array(hands_decoded[1]["pos"]))
                output["hand_distance"] = round(float(dist), 3)
                if output["gesture"] == "pinch": output["gesture"] = "resize"

        if connected:
            try:
                client_socket.sendall((json.dumps(output) + "\n").encode())
            except: connected = False

        cv2.putText(image, f"Dim: {output['dimension']} | Stab: {output['stability']}", (10, 30), 1, 1, (0,255,0), 2)
        cv2.imshow('Portal Engine v3', image)
        if cv2.waitKey(1) & 0xFF == 27: break

    cap.release()

if __name__ == "__main__":
    main()
