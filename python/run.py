import json
import urllib.request
import pandas as pd
import numpy as np

url = "http://localhost:22745/api/app/orders/weekly-product-consumption"
#url = "https://fmi.estd.ro/mops/data.json"

with urllib.request.urlopen(url) as response:
    data = json.load(response)

#print(type(data))
#print(data)



df = pd.DataFrame(data)
df.to_excel("mops_data.xlsx", index=False)


df["weekStart"] = pd.to_datetime(df["weekStart"])

df = (
    df
    .groupby(["productId", "productName", "weekStart"], as_index=False)
    .agg({"totalConsumed": "sum"})
    .sort_values(["productId", "weekStart"])
)
#print ("\r\n\r\n")
#print (df)

products = []

for (product_id, product_name), g in df.groupby(["productId", "productName"]):
    series = (
        g
        .set_index("weekStart")
        .sort_index()
        ["totalConsumed"]
    )

    products.append({
        "productId": product_id,
        "productName": product_name,
        "series": series
    })

for p in products:
    s = p["series"]
    full_index = pd.date_range(
        start=s.index.min(),
        end=s.index.max(),
        freq="W-MON"
    )
    p["series"] = s.reindex(full_index, fill_value=0)
    
#print ("\r\n----------------\r\n")
#print(products)

prediction_result = {
    "predictionByItem": []
}

MIN_TRAIN_WEEKS = 156   # ~3 ani
HORIZON = 4             # 4 săptămâni
STEP = 4                # mărim train-ul cu 4 săpt (1 lună)


from sklearn.linear_model import LinearRegression
from sklearn.preprocessing import OneHotEncoder

for p in products:

    series = p["series"].sort_index()

    # safety: dacă un produs are prea puține date, îl sărim
    if len(series) < MIN_TRAIN_WEEKS + HORIZON:
        continue

    # === construire dataframe serie ===
    df_ts = pd.DataFrame({
        "y": series.values,
        "month": series.index.month,
        "t": np.arange(len(series))
    })

    # === one-hot pentru lună ===
    enc = OneHotEncoder(sparse_output=False, drop="first")
    month_ohe = enc.fit_transform(df_ts[["month"]])

    X_all = np.column_stack([
        df_ts["t"].values,
        month_ohe
    ])

    y_all = df_ts["y"].values

    # === antrenare finală pe TOT istoricul ===
    model = LinearRegression()
    model.fit(X_all, y_all)

    # === predicție next week ===
    next_X = X_all[-1].copy()
    next_X[0] += 1   # incrementăm timpul
    next_X = next_X.reshape(1, -1)

    next_week_prediction = model.predict(next_X)[0]

    # === adăugăm în rezultat ===
    prediction_result["predictionByItem"].append({
        "productId": p["productId"],
        "productName": p["productName"],
        "predictedConsumption": int(round(next_week_prediction))
    })
    
    
print ("\r\n----------------\r\n")
print (prediction_result)
print ("\r\n----------------\r\n")



import requests
import json

url = "http://localhost:22745/api/app/orders/prediction-next-week"
#url = "https://fmi.estd.ro/mops/incoming.php"

response = requests.post(
    url,
    json=prediction_result,
    headers={"Content-Type": "application/json"}
)

print("Status:", response.status_code)
print("Response:", response.text)

