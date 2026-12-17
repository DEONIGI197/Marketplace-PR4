import json,subprocess,tempfile,time,os,urllib.request as u,urllib.error
def call(path,data=None,token='',method=None,status=200):
 r=u.Request('http://127.0.0.1:5187/api/'+path,json.dumps(data).encode() if data else None,{'Content-Type':'application/json','Authorization':'Bearer '+token},method=method)
 try: a=u.urlopen(r,timeout=5)
 except urllib.error.HTTPError as e:a=e
 raw=a.read()
 print(path,a.status)
 assert a.status==status,raw[:200]
 return json.loads(raw) if raw else None
with tempfile.TemporaryDirectory() as tmp:
 p=subprocess.Popen(['dotnet','bin/Debug/net8.0/Marketplace.Api.dll','--urls','http://127.0.0.1:5187'],cwd='Marketplace.Api',env=dict(os.environ,ConnectionStrings__Default='Data Source='+tmp+'/test.db'),stdout=subprocess.DEVNULL)
 try:
  for i in range(25):
   try: cat=call('categories')[0]['id'];break
   except urllib.error.URLError:time.sleep(.4)
  admin=call('auth/login',dict(login='admin',password='admin123'))['token']
  user=call('auth/register',dict(login='buyer42',password='Buyer123',confirmPassword='Buyer123'))['token']
  product=dict(name='Notebook',price=300,description='A5',categoryId=cat,stock=10,isAvailable=True)
  id=call('products',product,admin)['id']
  call('cart/items',dict(productId=id,quantity=1),user)
  call('cart/items',dict(productId=id,quantity=2147483647),user,status=400)
  assert call('cart',token=user)['total']==300
  def buy(q,m,code=200):
   return call('orders/buy-now',dict(productId=id,quantity=q,deliveryMethod=m,address='Moscow',pickupPointId=1),user,status=code)
  buy(1,'Delivery',400)
  buy(1,'Pickup')
  order=buy(2,'Delivery')
  assert order['totalAmount']==600
  oid=str(order['id'])
  st=call('admin/order-statuses',token=admin)[1]
  call('admin/orders/'+oid+'/status',dict(statusId=st['id']),admin,'PUT')
  product.update(price=450,stock=7)
  call('products/'+str(id),product,admin,'PUT')
  old=call('orders/'+oid,token=user)
  assert old['status']==st['name'] and old['items'][0]['priceAtPurchase']==300 and old['totalAmount']==600
  print('OK')
 finally:p.terminate();p.wait()

